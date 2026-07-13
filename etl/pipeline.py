"""
TaskFlow analytics ETL.

Reads the operational SQLite database (the append-only ``ActivityEvents`` log plus the current
``WorkItems``/``Projects``/``Users`` tables) and builds a small set of analytics tables in a
*separate* SQLite database. This models the real-world separation of transactional and analytical
workloads: the app stays fast because dashboards read precomputed tables, not live aggregations.

The transform functions are pure (DataFrame in, DataFrame out) so they can be unit-tested without a
database — see ``test_pipeline.py``. ``main()`` is the thin I/O wrapper.

Run:  python pipeline.py                 # uses the default backend DB paths
      python pipeline.py --source X --target Y
"""

from __future__ import annotations

import argparse
import json
import os
from datetime import datetime, timezone
from pathlib import Path

import pandas as pd
from sqlalchemy import create_engine

# WorkItemStatus enum values as stored (INTEGER) by EF Core. Kept here so the ETL never has to
# reach into the C# code — this is the documented contract between the two.
STATUS_DONE = 3

# Defaults point at the backend's local SQLite files, but can be overridden by env vars — the
# Docker image sets these to the shared volume paths so container runs need no path arguments.
ETL_DIR = Path(__file__).resolve().parent
BACKEND_DB_DIR = ETL_DIR.parent / "backend" / "TaskFlow.Api"
DEFAULT_SOURCE = Path(os.environ.get("TASKFLOW_SOURCE_DB", str(BACKEND_DB_DIR / "taskflow.db")))
DEFAULT_TARGET = Path(os.environ.get("TASKFLOW_TARGET_DB", str(BACKEND_DB_DIR / "analytics.db")))


# --------------------------------------------------------------------------------------------------
# Pure transforms
# --------------------------------------------------------------------------------------------------

def _status_change_events(events: pd.DataFrame) -> pd.DataFrame:
    """WorkItem StatusChanged events with the target status parsed out of the JSON payload."""
    mask = (events["EntityType"] == "WorkItem") & (events["Action"] == "StatusChanged")
    changes = events.loc[mask, ["EntityId", "PayloadJson", "CreatedAt"]].copy()
    changes["NewStatus"] = changes["PayloadJson"].apply(
        lambda s: (json.loads(s) if isinstance(s, str) and s else {}).get("NewStatus")
    )
    changes["CreatedAt"] = pd.to_datetime(changes["CreatedAt"], errors="coerce")
    return changes


def build_task_cycle(events: pd.DataFrame, workitems: pd.DataFrame, projects: pd.DataFrame) -> pd.DataFrame:
    """
    One row per task that has reached Done, with how long it took (creation → completion) and
    whether it was reopened. Completion time comes from the audit log (the StatusChanged→Done
    event), so cycle time reflects real workflow history, not just the current row.
    """
    columns = ["task_id", "project_id", "project_name", "title",
               "created_at", "completed_at", "cycle_hours", "was_reopened"]

    changes = _status_change_events(events)
    done = changes[changes["NewStatus"] == "Done"]
    if done.empty:
        return pd.DataFrame(columns=columns)

    # Completion = the latest Done transition; reopened = entered Done more than once.
    completed_at = done.groupby("EntityId")["CreatedAt"].max()
    done_count = done.groupby("EntityId")["CreatedAt"].size()

    facts = pd.DataFrame({"completed_at": completed_at, "done_count": done_count}).reset_index()
    facts = facts.rename(columns={"EntityId": "task_id"})

    wi = workitems.rename(columns={"Id": "task_id", "ProjectId": "project_id",
                                   "Title": "title", "CreatedAt": "created_at"})
    facts = facts.merge(wi[["task_id", "project_id", "title", "created_at"]], on="task_id", how="inner")

    proj = projects.rename(columns={"Id": "project_id", "Name": "project_name"})
    facts = facts.merge(proj[["project_id", "project_name"]], on="project_id", how="left")

    facts["created_at"] = pd.to_datetime(facts["created_at"], errors="coerce")
    facts["cycle_hours"] = (facts["completed_at"] - facts["created_at"]).dt.total_seconds() / 3600.0
    facts["was_reopened"] = (facts["done_count"] > 1).astype(int)

    facts["created_at"] = facts["created_at"].dt.strftime("%Y-%m-%d %H:%M:%S")
    facts["completed_at"] = facts["completed_at"].dt.strftime("%Y-%m-%d %H:%M:%S")
    return facts[columns].sort_values("completed_at").reset_index(drop=True)


def build_daily_throughput(events: pd.DataFrame, workitems: pd.DataFrame, projects: pd.DataFrame) -> pd.DataFrame:
    """Per day and project: how many tasks were created and how many were completed."""
    columns = ["date", "project_id", "project_name", "tasks_created", "tasks_completed"]

    wi = workitems.rename(columns={"Id": "task_id", "ProjectId": "project_id"})[["task_id", "project_id"]]

    created = events[(events["EntityType"] == "WorkItem") & (events["Action"] == "Created")][["EntityId", "CreatedAt"]].copy()
    created["date"] = pd.to_datetime(created["CreatedAt"], errors="coerce").dt.strftime("%Y-%m-%d")
    created = created.merge(wi, left_on="EntityId", right_on="task_id", how="inner")
    created_agg = created.groupby(["date", "project_id"]).size().rename("tasks_created")

    done = _status_change_events(events)
    done = done[done["NewStatus"] == "Done"].copy()
    done["date"] = done["CreatedAt"].dt.strftime("%Y-%m-%d")
    done = done.merge(wi, left_on="EntityId", right_on="task_id", how="inner")
    done_agg = done.groupby(["date", "project_id"]).size().rename("tasks_completed")

    combined = pd.concat([created_agg, done_agg], axis=1).fillna(0).reset_index()
    if combined.empty:
        return pd.DataFrame(columns=columns)
    combined["tasks_created"] = combined["tasks_created"].astype(int)
    combined["tasks_completed"] = combined["tasks_completed"].astype(int)

    proj = projects.rename(columns={"Id": "project_id", "Name": "project_name"})
    combined = combined.merge(proj[["project_id", "project_name"]], on="project_id", how="left")
    return combined[columns].sort_values(["date", "project_name"]).reset_index(drop=True)


def build_user_workload(workitems: pd.DataFrame, users: pd.DataFrame, as_of: str) -> pd.DataFrame:
    """Current snapshot per assignee: open (not Done) vs completed (Done) task counts."""
    columns = ["user_id", "user_name", "open_tasks", "completed_tasks", "as_of"]

    assigned = workitems[workitems["AssigneeId"].notna()].copy()
    assigned["is_done"] = assigned["Status"] == STATUS_DONE

    grp = assigned.groupby("AssigneeId")["is_done"]
    workload = pd.DataFrame({
        "completed_tasks": grp.sum().astype(int),
        "open_tasks": (grp.size() - grp.sum()).astype(int),
    }).reset_index().rename(columns={"AssigneeId": "user_id"})

    u = users.rename(columns={"Id": "user_id", "Name": "user_name"})
    workload = workload.merge(u[["user_id", "user_name"]], on="user_id", how="left")
    workload["as_of"] = as_of
    return workload[columns].sort_values("user_name").reset_index(drop=True)


# --------------------------------------------------------------------------------------------------
# I/O wrapper
# --------------------------------------------------------------------------------------------------

def read_operational(source: Path) -> dict[str, pd.DataFrame]:
    engine = create_engine(f"sqlite:///{source}")
    try:
        with engine.connect() as conn:
            return {
                "users": pd.read_sql("SELECT * FROM Users", conn),
                "projects": pd.read_sql("SELECT * FROM Projects", conn),
                "workitems": pd.read_sql("SELECT * FROM WorkItems", conn),
                "events": pd.read_sql("SELECT * FROM ActivityEvents", conn),
            }
    finally:
        engine.dispose()


def write_analytics(target: Path, tables: dict[str, pd.DataFrame]) -> None:
    engine = create_engine(f"sqlite:///{target}")
    try:
        with engine.begin() as conn:
            for name, df in tables.items():
                df.to_sql(name, conn, if_exists="replace", index=False)
    finally:
        engine.dispose()


def run(source: Path, target: Path) -> dict[str, int]:
    data = read_operational(source)
    as_of = datetime.now(timezone.utc).strftime("%Y-%m-%d %H:%M:%S")

    tables = {
        "fact_task_cycle": build_task_cycle(data["events"], data["workitems"], data["projects"]),
        "agg_daily_throughput": build_daily_throughput(data["events"], data["workitems"], data["projects"]),
        "agg_user_workload": build_user_workload(data["workitems"], data["users"], as_of),
        "etl_metadata": pd.DataFrame([{"last_run_at": as_of}]),
    }
    write_analytics(target, tables)
    return {name: len(df) for name, df in tables.items()}


def main() -> None:
    parser = argparse.ArgumentParser(description="Build TaskFlow analytics tables from the operational DB.")
    parser.add_argument("--source", type=Path, default=DEFAULT_SOURCE, help="Operational SQLite DB path.")
    parser.add_argument("--target", type=Path, default=DEFAULT_TARGET, help="Analytics SQLite DB path to write.")
    args = parser.parse_args()

    if not args.source.exists():
        raise SystemExit(f"Operational database not found: {args.source}\n"
                         f"Run the API once to create and seed it, then try again.")

    counts = run(args.source, args.target)
    print(f"ETL complete -> {args.target}")
    for name, n in counts.items():
        print(f"  {name}: {n} rows")


if __name__ == "__main__":
    main()
