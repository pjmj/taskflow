"""
Generate synthetic demo history in the operational TaskFlow database so the analytics dashboard has
real trends to show (the built-in app seed is a single day of ~5 tasks).

This is a **development/demo tool**, not part of the app. It creates two dedicated "synthetic"
projects (with fixed ids) full of tasks spread over the last several weeks, each with matching
``ActivityEvents`` (Created, StatusChanged→Done, …) so the ETL can derive throughput and cycle time
exactly as it would from real usage. It is **idempotent**: every run first removes the data from its
own synthetic projects, then regenerates it. The app's original seed data is never touched.

Run:  python seed_data.py           # uses the default backend DB path
      python seed_data.py --source X
"""

from __future__ import annotations

import argparse
import json
import os
import random
import sqlite3
import uuid
from datetime import datetime, timedelta, timezone
from pathlib import Path

# Overridable via env var; the Docker image sets it to the shared volume path.
ETL_DIR = Path(__file__).resolve().parent
DEFAULT_SOURCE = Path(os.environ.get(
    "TASKFLOW_SOURCE_DB", str(ETL_DIR.parent / "backend" / "TaskFlow.Api" / "taskflow.db")))

# Fixed ids so re-runs can find and clear the previously generated data.
SYNTHETIC_PROJECTS = [
    ("11111111-1111-1111-1111-111111111111", "Mobile App Launch", "Ship the native iOS and Android apps."),
    ("22222222-2222-2222-2222-222222222222", "Platform Reliability", "Harden infrastructure and on-call."),
]

STATUS_TODO, STATUS_IN_PROGRESS, STATUS_IN_REVIEW, STATUS_DONE = 0, 1, 2, 3
WEEKS_OF_HISTORY = 8
TASKS_PER_PROJECT = 32

random.seed(42)  # reproducible demo data


def guid() -> str:
    return str(uuid.uuid4()).upper()


def ef_datetime(dt: datetime) -> str:
    """Format a datetime the way EF Core stores it in SQLite: 'YYYY-MM-DD HH:MM:SS.fffffff'."""
    return dt.strftime("%Y-%m-%d %H:%M:%S.") + f"{dt.microsecond:06d}0"


def clear_previous(cur: sqlite3.Cursor, project_ids: list[str]) -> None:
    """Remove any data from prior runs belonging to the synthetic projects (children first)."""
    placeholders = ",".join("?" for _ in project_ids)
    task_ids = [r[0] for r in cur.execute(
        f"SELECT Id FROM WorkItems WHERE ProjectId IN ({placeholders})", project_ids)]
    if task_ids:
        tph = ",".join("?" for _ in task_ids)
        cur.execute(f"DELETE FROM ActivityEvents WHERE EntityType='WorkItem' AND EntityId IN ({tph})", task_ids)
        cur.execute(f"DELETE FROM Comments WHERE WorkItemId IN ({tph})", task_ids)
    cur.execute(f"DELETE FROM ActivityEvents WHERE EntityType='Project' AND EntityId IN ({placeholders})", project_ids)
    cur.execute(f"DELETE FROM WorkItems WHERE ProjectId IN ({placeholders})", project_ids)
    cur.execute(f"DELETE FROM Projects WHERE Id IN ({placeholders})", project_ids)


def add_event(events: list, entity_type: str, entity_id: str, action: str,
              actor_id: str, when: datetime, payload: dict | None = None) -> None:
    events.append((guid(), entity_type, entity_id, action, actor_id,
                   json.dumps(payload) if payload else "{}", ef_datetime(when)))


def generate(cur: sqlite3.Cursor) -> dict[str, int]:
    users = cur.execute("SELECT Id, Email FROM Users").fetchall()
    if not users:
        raise SystemExit("No users found. Run the API once to seed the base data first.")
    by_email = {email: uid for uid, email in users}
    owner = by_email.get("maya@taskflow.dev", users[0][0])
    assignees = [by_email[e] for e in
                 ("devon@taskflow.dev", "priya@taskflow.dev", "sam@taskflow.dev", "maya@taskflow.dev")
                 if e in by_email] or [users[0][0]]

    project_ids = [pid for pid, _, _ in SYNTHETIC_PROJECTS]
    clear_previous(cur, project_ids)

    now = datetime.now(timezone.utc).replace(tzinfo=None)
    start = now - timedelta(weeks=WEEKS_OF_HISTORY)

    projects_rows, workitem_rows, events = [], [], []

    for pid, name, desc in SYNTHETIC_PROJECTS:
        projects_rows.append((pid, name, desc, owner, ef_datetime(start)))
        add_event(events, "Project", pid, "Created", owner, start, {"Name": name})

        for i in range(1, TASKS_PER_PROJECT + 1):
            task_id = guid()
            assignee = assignees[i % len(assignees)]
            priority = random.randint(0, 3)
            created = start + timedelta(days=random.randint(0, WEEKS_OF_HISTORY * 7 - 1),
                                        hours=random.randint(8, 17), minutes=random.randint(0, 59))
            updated = created
            status = STATUS_TODO

            add_event(events, "WorkItem", task_id, "Created", assignee, created,
                      {"Title": f"{name} task {i}", "Priority": priority})

            roll = random.random()
            if roll < 0.70:  # completed
                in_prog = created + timedelta(days=random.randint(0, 2), hours=random.randint(1, 6))
                done = in_prog + timedelta(days=random.randint(1, 12), hours=random.randint(1, 8))
                if done > now:
                    done = now - timedelta(hours=random.randint(1, 24))
                add_event(events, "WorkItem", task_id, "StatusChanged", assignee, in_prog, {"NewStatus": "InProgress"})
                add_event(events, "WorkItem", task_id, "StatusChanged", assignee, done, {"NewStatus": "Done"})
                # ~12% get reopened then completed again (exercises was_reopened).
                if random.random() < 0.12:
                    reopened = done + timedelta(days=random.randint(1, 4))
                    redone = reopened + timedelta(days=random.randint(1, 5))
                    if redone > now:
                        redone = now - timedelta(hours=random.randint(1, 12))
                    add_event(events, "WorkItem", task_id, "StatusChanged", assignee, reopened, {"NewStatus": "InProgress"})
                    add_event(events, "WorkItem", task_id, "StatusChanged", assignee, redone, {"NewStatus": "Done"})
                    updated = redone
                else:
                    updated = done
                status = STATUS_DONE
            elif roll < 0.85:  # in progress
                in_prog = created + timedelta(days=random.randint(0, 3))
                add_event(events, "WorkItem", task_id, "StatusChanged", assignee, in_prog, {"NewStatus": "InProgress"})
                status, updated = STATUS_IN_PROGRESS, in_prog
            elif roll < 0.93:  # in review
                rev = created + timedelta(days=random.randint(1, 5))
                add_event(events, "WorkItem", task_id, "StatusChanged", assignee, rev, {"NewStatus": "InReview"})
                status, updated = STATUS_IN_REVIEW, rev
            # else: stays Todo

            workitem_rows.append((task_id, pid, f"{name} task {i}",
                                  "Synthetic demo task for analytics.", status, priority,
                                  assignee, None, ef_datetime(created), ef_datetime(updated)))

    cur.executemany(
        "INSERT INTO Projects (Id, Name, Description, OwnerId, CreatedAt) VALUES (?,?,?,?,?)",
        projects_rows)
    cur.executemany(
        "INSERT INTO WorkItems (Id, ProjectId, Title, Description, Status, Priority, AssigneeId, DueDate, CreatedAt, UpdatedAt) "
        "VALUES (?,?,?,?,?,?,?,?,?,?)", workitem_rows)
    cur.executemany(
        "INSERT INTO ActivityEvents (Id, EntityType, EntityId, Action, ActorId, PayloadJson, CreatedAt) "
        "VALUES (?,?,?,?,?,?,?)", events)

    return {"projects": len(projects_rows), "work_items": len(workitem_rows), "events": len(events)}


def main() -> None:
    parser = argparse.ArgumentParser(description="Seed synthetic demo history into the operational DB.")
    parser.add_argument("--source", type=Path, default=DEFAULT_SOURCE, help="Operational SQLite DB path.")
    args = parser.parse_args()

    if not args.source.exists():
        raise SystemExit(f"Operational database not found: {args.source}\n"
                         f"Run the API once to create and seed it, then try again.")

    conn = sqlite3.connect(str(args.source))
    try:
        conn.execute("PRAGMA foreign_keys = ON")
        cur = conn.cursor()
        counts = generate(cur)
        conn.commit()
    finally:
        conn.close()

    print(f"Seeded synthetic demo history into {args.source}")
    for name, n in counts.items():
        print(f"  {name}: {n}")
    print("Next: run  python pipeline.py  to rebuild the analytics tables.")


if __name__ == "__main__":
    main()
