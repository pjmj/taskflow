"""Unit tests for the pure ETL transforms. No database required — DataFrames in, DataFrames out."""

import json

import pandas as pd

from pipeline import build_daily_throughput, build_task_cycle, build_user_workload

# --- Fixtures: tiny operational snapshots in the same shape as the EF SQLite tables --------------

USERS = pd.DataFrame([
    {"Id": "U1", "Name": "Alice"},
    {"Id": "U2", "Name": "Bob"},
])

PROJECTS = pd.DataFrame([
    {"Id": "P1", "Name": "Alpha"},
])

WORKITEMS = pd.DataFrame([
    # T1: created then completed (assigned to Alice)
    {"Id": "T1", "ProjectId": "P1", "Title": "Task 1", "Status": 3, "AssigneeId": "U1", "CreatedAt": "2026-01-01 09:00:00"},
    # T2: created, still open/in-progress (assigned to Bob)
    {"Id": "T2", "ProjectId": "P1", "Title": "Task 2", "Status": 1, "AssigneeId": "U2", "CreatedAt": "2026-01-02 09:00:00"},
    # T3: reopened then completed (assigned to Alice)
    {"Id": "T3", "ProjectId": "P1", "Title": "Task 3", "Status": 3, "AssigneeId": "U1", "CreatedAt": "2026-01-01 09:00:00"},
])


def _status_event(entity_id, new_status, when):
    return {"EntityType": "WorkItem", "EntityId": entity_id, "Action": "StatusChanged",
            "PayloadJson": json.dumps({"NewStatus": new_status}), "CreatedAt": when}


def _created_event(entity_id, when):
    return {"EntityType": "WorkItem", "EntityId": entity_id, "Action": "Created",
            "PayloadJson": "{}", "CreatedAt": when}


EVENTS = pd.DataFrame([
    _created_event("T1", "2026-01-01 09:00:00"),
    _status_event("T1", "Done", "2026-01-01 21:00:00"),          # 12h cycle
    _created_event("T2", "2026-01-02 09:00:00"),
    _status_event("T2", "InProgress", "2026-01-02 10:00:00"),
    _created_event("T3", "2026-01-01 09:00:00"),
    _status_event("T3", "Done", "2026-01-02 09:00:00"),          # first done
    _status_event("T3", "InProgress", "2026-01-03 09:00:00"),    # reopened
    _status_event("T3", "Done", "2026-01-04 09:00:00"),          # done again (latest)
])


def test_task_cycle_computes_hours_and_reopened():
    facts = build_task_cycle(EVENTS, WORKITEMS, PROJECTS).set_index("task_id")

    # Only completed tasks appear; T2 (never Done) is excluded.
    assert set(facts.index) == {"T1", "T3"}

    assert facts.loc["T1", "cycle_hours"] == 12.0
    assert facts.loc["T1", "was_reopened"] == 0
    assert facts.loc["T1", "project_name"] == "Alpha"

    # T3 completion uses the LATEST Done (Jan 4), so cycle = 3 days = 72h, and it is flagged reopened.
    assert facts.loc["T3", "cycle_hours"] == 72.0
    assert facts.loc["T3", "was_reopened"] == 1


def test_daily_throughput_counts_created_and_completed():
    tp = build_daily_throughput(EVENTS, WORKITEMS, PROJECTS).set_index("date")

    # Two tasks created on Jan 1, one on Jan 2.
    assert tp.loc["2026-01-01", "tasks_created"] == 2
    assert tp.loc["2026-01-02", "tasks_created"] == 1

    # Completions land on the day of the Done event: T1 on Jan 1, T3's latest Done on Jan 4.
    assert tp.loc["2026-01-01", "tasks_completed"] == 1
    assert tp.loc["2026-01-04", "tasks_completed"] == 1


def test_user_workload_splits_open_and_completed():
    wl = build_user_workload(WORKITEMS, USERS, as_of="2026-01-05 00:00:00").set_index("user_name")

    # Alice: T1 + T3 both Done -> 2 completed, 0 open.
    assert wl.loc["Alice", "completed_tasks"] == 2
    assert wl.loc["Alice", "open_tasks"] == 0
    # Bob: T2 in progress -> 0 completed, 1 open.
    assert wl.loc["Bob", "completed_tasks"] == 0
    assert wl.loc["Bob", "open_tasks"] == 1
    assert wl.loc["Alice", "as_of"] == "2026-01-05 00:00:00"
