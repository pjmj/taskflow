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
> Full instructions are added as each component lands. The target developer experience is a
> single `docker-compose up` that starts the database, API, and front end.

```bash
# (planned)
docker-compose up
# Frontend:  http://localhost:5173
# API:       http://localhost:8080
# Swagger:   http://localhost:8080/swagger
```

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
| M0 | Foundations & documentation | ✅ In progress |
| M1 | Backend core (API, EF Core, CRUD) | ⬜ Planned |
| M2 | Auth, RBAC & audit logging | ⬜ Planned |
| M3 | React front end | ⬜ Planned |
| M4 | GraphQL endpoint | ⬜ Planned |
| M5 | Python ETL + analytics dashboard | ⬜ Planned |
| M6 | Containerization | ⬜ Planned |
| M7 | CI/CD + Azure deploy | ⬜ Planned |
| M8 | UX writeup & final polish | ⬜ Planned |

---
_TaskFlow is a personal portfolio project. Licensed under [MIT](LICENSE)._
