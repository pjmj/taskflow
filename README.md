# TaskFlow

A full-stack **task & project management platform** — a Trello/Asana-style board where teams
create projects, track tasks through a workflow, and view delivery analytics built from an
automated data pipeline.

TaskFlow is a portfolio project built to demonstrate end-to-end software engineering: a modern
React front end, an ASP.NET Core API exposing both REST and GraphQL, a relational database with
role-based access control and audit logging, a Python ETL pipeline feeding an analytics
dashboard, and a containerized CI/CD deployment to Azure.

---

## Table of contents
- [What it does](#what-it-does)
- [Architecture](#architecture)
- [Tech stack](#tech-stack)
- [Project structure](#project-structure)
- [Running locally](#running-locally)
- [Documentation](#documentation)
- [Re-skinning for another domain](#re-skinning-for-another-domain)
- [Project status](#project-status)

---

## What it does
- **Projects & tasks** — create projects, add tasks, move them across a Kanban board
  (To Do → In Progress → In Review → Done), assign owners, set priority and due dates.
- **Collaboration** — comment on tasks; every change is recorded.
- **Roles & security** — JWT authentication with role-based access (Admin / Manager / Member /
  Viewer) and an append-only audit log of every change.
- **Analytics** — a Python pipeline transforms raw activity events into analytics tables that
  power a dashboard: throughput over time, cycle time, and per-user workload.

## Architecture

```
React SPA  ──REST / GraphQL──▶  ASP.NET Core API  ──EF Core──▶  Azure SQL (operational)
                                                                      │
                                                          Python ETL (pandas, scheduled)
                                                                      │
                                                                      ▼
                                                            Analytics schema ──▶ Dashboard
```

See [`PLAN.md`](PLAN.md) for the full architecture, data model, API surface, and milestone roadmap.

## Tech stack
| Layer | Technology |
|---|---|
| Frontend | React 18 + TypeScript (Vite), React Query |
| Backend | ASP.NET Core 8 Web API — REST + GraphQL (HotChocolate) |
| Database | Azure SQL (SQL Server) via EF Core |
| Auth | JWT bearer tokens, role-based access control |
| Data pipeline | Python 3.12 + pandas + SQLAlchemy |
| Containers | Docker, docker-compose |
| CI/CD | Azure DevOps Pipelines (+ GitHub Actions mirror) |
| Cloud | Azure Container Registry, Azure SQL, AKS |

## Project structure
```
taskflow/
├── docs/        Requirements, personas, and UX/usability documentation
├── frontend/    React + TypeScript single-page app
├── backend/     ASP.NET Core solution (Api / Domain / Infrastructure / Tests)
├── etl/         Python ETL + automation scripts
├── k8s/         Kubernetes manifests
├── docker-compose.yml
├── azure-pipelines.yml
└── PLAN.md      Architecture + milestone roadmap
```

## Running locally

### Backend API (available now)
Requires the .NET SDK. Local development uses **SQLite** by default, so no database server or
Docker is needed — the app creates and seeds the database on first run.

```bash
cd backend
dotnet run --project TaskFlow.Api --urls http://localhost:5080
# Swagger UI:  http://localhost:5080/swagger
# Projects:    http://localhost:5080/api/projects
```

### Authentication
Endpoints require a JWT. Get one from `POST /api/auth/login`, then send it as
`Authorization: Bearer <token>`. In Swagger UI, click **Authorize** and paste the token.

The seeded demo accounts (all share the password `Password123!`) map to the four roles:

| Email | Role | Can |
|---|---|---|
| `sam@taskflow.dev` | Admin | everything |
| `maya@taskflow.dev` | Manager | manage projects, view analytics |
| `devon@taskflow.dev` | Member | create/update tasks, comment |
| `priya@taskflow.dev` | Viewer | read-only |

Roles are enforced **server-side** on every endpoint; the browser-visible UI is never the only
guard. Self-registration (`POST /api/auth/register`) always creates a Member — elevated roles are
granted by an Admin.

Run the test suite (service unit tests + auth + HTTP authorization integration tests):
```bash
cd backend
dotnet test
```

To target SQL Server / Azure SQL instead, set `Database:Provider` to `SqlServer` and supply the
`ConnectionStrings:SqlServer` value (see `backend/TaskFlow.Api/appsettings.json`).

### Full stack (planned)
The target developer experience is a single `docker-compose up` (added in M6) that starts the
database, API, and front end together.

## Documentation
The docs below are written for a **non-technical audience** to demonstrate requirements-gathering
and user-centered design — not just code:
- [`docs/REQUIREMENTS.md`](docs/REQUIREMENTS.md) — plain-language requirements and scope.
- [`docs/PERSONAS.md`](docs/PERSONAS.md) — who the users are and what they need.
- [`docs/UX.md`](docs/UX.md) — design decisions, iterations, and usability-testing findings.

## Re-skinning for another domain
TaskFlow is intentionally domain-neutral. To re-target it (e.g. work orders for manufacturing,
care tasks for healthcare, trade tickets for fintech) you change **only**:
1. `docs/REQUIREMENTS.md` and `docs/PERSONAS.md` (the story), and
2. UI labels/terminology.

The data model, API, pipeline, and infrastructure stay the same.

## Project status
Built in milestones; see [`PLAN.md`](PLAN.md) for the roadmap.

| Milestone | Description | Status |
|---|---|---|
| M0 | Foundations & documentation | ✅ Done |
| M1 | Backend core (API, EF Core, CRUD) | ✅ Done |
| M2 | Auth, RBAC & audit logging | ✅ Done |
| M3 | React front end | ⬜ Planned |
| M4 | GraphQL endpoint | ⬜ Planned |
| M5 | Python ETL + analytics dashboard | ⬜ Planned |
| M6 | Containerization | ⬜ Planned |
| M7 | CI/CD + Azure deploy | ⬜ Planned |
| M8 | UX writeup & final polish | ⬜ Planned |

---
_TaskFlow is a personal portfolio project. Licensed under [MIT](LICENSE)._
