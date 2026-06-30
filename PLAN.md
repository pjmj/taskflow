# TaskFlow — Portfolio Project Plan

A generic, re-skinnable **task & project management platform** built to demonstrate full-stack,
cloud, DevOps, data-pipeline, and user-centered-design skills for software engineering roles.

> **Portability note:** The architecture stays domain-neutral. To target a specific employer,
> you swap only `docs/REQUIREMENTS.md` + `docs/PERSONAS.md` and re-label the UI (e.g. "work orders"
> for manufacturing, "care tasks" for healthtech). The code does not change.

---

## 1. Skill → Feature Traceability

| Job qualification | Where it lives in TaskFlow |
|---|---|
| Full-stack, modern framework | React (TS) front end + ASP.NET Core Web API |
| CI/CD (Azure DevOps) | `azure-pipelines.yml`: build → test → containerize → deploy |
| Cloud (Azure) + Docker/K8s | Azure Container Registry + Azure SQL + AKS manifests in `/k8s` |
| Relational DB + SQL + API design | Azure SQL via EF Core; REST **and** GraphQL endpoints |
| Communicate w/ non-technical staff | `docs/REQUIREMENTS.md`, `docs/PERSONAS.md` |
| Regulated/high-security (desired) | RBAC + audit logging + JWT auth |
| User-centered design + usability testing | `docs/UX.md` — design iterations + usability-test writeup |
| ETL / data pipelining (desired) | Python pipeline: raw activity events → transform → analytics tables |
| Python (services/automation, desired) | ETL job + seed/report automation scripts in `/etl` |

---

## 2. Architecture

```
┌─────────────┐     REST / GraphQL      ┌────────────────────┐
│  React SPA  │ ──────────────────────▶ │  ASP.NET Core API  │
│ (Vite + TS) │ ◀────────────────────── │   (.NET 8)         │
└─────────────┘        JWT auth         └─────────┬──────────┘
                                                  │ EF Core
                                                  ▼
                                        ┌────────────────────┐
                                        │   Azure SQL DB     │
                                        │ (operational data) │
                                        └─────────┬──────────┘
                                                  │  reads raw events
                                                  ▼
                                        ┌────────────────────┐
                                        │  Python ETL job    │
                                        │ (pandas, scheduled)│
                                        └─────────┬──────────┘
                                                  │ writes analytics tables
                                                  ▼
                                        ┌────────────────────┐
                                        │  Analytics schema  │ ◀── Dashboard reads
                                        └────────────────────┘
```

### Tech stack
- **Frontend:** React 18 + TypeScript + Vite, React Query, a component lib (MUI or shadcn-style)
- **Backend:** ASP.NET Core 8 Web API; REST controllers + GraphQL via **HotChocolate**
- **ORM/DB:** EF Core + **Azure SQL** (SQL Server)
- **Auth:** JWT bearer tokens; role-based access (Admin / Manager / Member / Viewer)
- **ETL:** Python 3.12 + pandas + SQLAlchemy; runs as a scheduled job
- **Containers:** Docker per service; `docker-compose.yml` for local dev
- **CI/CD:** Azure DevOps Pipelines (mirrorable to GitHub Actions)
- **Cloud:** Azure Container Registry, Azure SQL, AKS (basic manifests)

---

## 3. Data Model (operational schema)

- **User** (id, name, email, role, created_at)
- **Project** (id, name, description, owner_id, created_at)
- **Task** (id, project_id, title, description, status, priority, assignee_id, due_date,
  created_at, updated_at)
- **Comment** (id, task_id, author_id, body, created_at)
- **ActivityEvent** (id, entity_type, entity_id, action, actor_id, payload_json, created_at)
  — the append-only event log that feeds the ETL pipeline and doubles as the **audit log**.

### Analytics schema (ETL output)
- **fact_task_cycle** (task_id, project_id, created_at, completed_at, cycle_hours, was_reopened)
- **agg_daily_throughput** (date, project_id, tasks_completed, tasks_created)
- **agg_user_workload** (date, user_id, open_tasks, completed_tasks)

---

## 4. API Surface (initial)

REST:
- `POST /auth/login`, `POST /auth/register`
- `GET/POST /projects`, `GET/PUT/DELETE /projects/{id}`
- `GET/POST /projects/{id}/tasks`, `GET/PUT/DELETE /tasks/{id}`
- `POST /tasks/{id}/comments`
- `GET /analytics/throughput`, `GET /analytics/cycle-time` (reads analytics schema)

GraphQL (HotChocolate):
- `query { project(id) { tasks { ... } } }` — demonstrates nested fetching vs REST
- Used as the talking point for "REST **and** GraphQL API design".

---

## 5. Repository Layout

```
taskflow/
├── README.md                 # project overview + the re-skin instructions
├── PLAN.md                   # this file
├── docs/
│   ├── REQUIREMENTS.md       # plain-language requirements (non-technical audience)
│   ├── PERSONAS.md           # user personas + scenarios
│   └── UX.md                 # design iterations + usability-test writeup
├── frontend/                 # React + TS (Vite)
├── backend/                  # ASP.NET Core solution
│   ├── TaskFlow.Api/
│   ├── TaskFlow.Domain/
│   ├── TaskFlow.Infrastructure/
│   └── TaskFlow.Tests/
├── etl/                      # Python ETL + automation scripts
│   ├── pipeline.py
│   ├── seed_data.py
│   └── requirements.txt
├── k8s/                      # Kubernetes manifests (deploy, service, ingress)
├── docker-compose.yml
└── azure-pipelines.yml       # CI/CD
```

---

## 6. Milestone Roadmap

Each milestone is independently demoable and commit-worthy — good for a clean Git history.

**M0 — Foundations & docs (the differentiator)**
- README, REQUIREMENTS.md, PERSONAS.md, UX.md skeletons
- Repo + folder scaffolding, `.gitignore`, license

**M1 — Backend core**
- ASP.NET Core API, EF Core models + migrations, SQL Server in Docker
- CRUD for projects/tasks/comments; seed script
- Unit tests for service layer

**M2 — Auth, RBAC & audit logging (security story)**
- JWT auth, role-based authorization policies
- ActivityEvent logging on every mutation (audit trail)

**M3 — Frontend**
- React board view (columns by status), task detail, login
- React Query data layer; loading/empty/error states (UX polish)

**M4 — GraphQL endpoint**
- HotChocolate alongside REST; one nested query for the design talking point

**M5 — Python ETL + analytics dashboard**
- `pipeline.py` reads ActivityEvent → builds fact/agg tables
- Analytics endpoints + a dashboard page (charts)

**M6 — Containerization**
- Dockerfiles per service, `docker-compose` for full local stack

**M7 — CI/CD + Azure deploy**
- `azure-pipelines.yml`: restore → test → build images → push to ACR → deploy
- Basic AKS manifests; documented manual-deploy fallback

**M8 — UX writeup & final polish**
- Run a small usability test (3–5 people), record findings + the iteration you made
- Architecture diagram, screenshots, "how to run" in README
