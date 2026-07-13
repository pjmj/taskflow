# TaskFlow ETL

A small Python (pandas + SQLAlchemy) batch job that turns the operational database into analytics
tables the dashboard reads. It models the separation of **transactional** vs **analytical**
workloads: the app never computes dashboard aggregates live — this job precomputes them, and the UI
shows a "data as of" timestamp.

```
taskflow.db  ──(read: ActivityEvents + WorkItems/Projects/Users)──►  pipeline.py  ──►  analytics.db
```

## What it builds (`analytics.db`)
| Table | Grain | Contents |
|---|---|---|
| `fact_task_cycle` | one completed task | created→completed cycle hours, `was_reopened` |
| `agg_daily_throughput` | day × project | tasks created vs. completed |
| `agg_user_workload` | user (snapshot) | open vs. completed task counts |
| `etl_metadata` | one row | `last_run_at` (the dashboard's "data as of") |

Cycle time and throughput are derived from the **append-only `ActivityEvents` log** (a task's
completion time is the timestamp of its `StatusChanged → Done` event), so they reflect real workflow
history. `agg_user_workload` is a *current snapshot* dated with the run time — not a historical
per-day replay.

## Setup
```bash
cd etl
python -m venv .venv
.venv/Scripts/activate       # Windows;  source .venv/bin/activate on macOS/Linux
pip install -r requirements.txt
```

## Run
```bash
# 1. (optional, demo) generate weeks of synthetic history so charts have trends:
python seed_data.py

# 2. build the analytics tables:
python pipeline.py
```
Both default to the backend's SQLite files
(`../backend/TaskFlow.Api/taskflow.db` and `.../analytics.db`); override with `--source` / `--target`.
`seed_data.py` is a **dev/demo tool** — it only touches its own two synthetic projects and is
idempotent. `pipeline.py` is idempotent too (it replaces the analytics tables each run).

The API serves the results at `GET /api/analytics/*` (Manager/Admin only).

## Test
```bash
pytest            # unit-tests the pure transforms in pipeline.py
```
