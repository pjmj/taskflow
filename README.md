# TaskFlow

A full-stack **task & project management platform** — a Trello/Asana-style board where teams
create projects, track tasks through a workflow, and view delivery analytics built from an
automated data pipeline.

TaskFlow is a portfolio project built to demonstrate end-to-end software engineering: a modern
React front end, an ASP.NET Core API exposing both REST and GraphQL, a relational database with
role-based access control and audit logging, a Python ETL pipeline feeding an analytics
dashboard, and a containerized CI/CD deployment to Azure.

> **Quick start:** with Docker installed, run `docker compose up --build` and open
> **http://localhost:8080** — log in with a demo account (e.g. `maya@taskflow.dev` /
> `Password123!`). Details in [Run with Docker](#run-with-docker-full-stack-one-command).

---

## Table of contents
- [What it does](#what-it-does)
- [Architecture](#architecture)
- [Tech stack](#tech-stack)
- [Project structure](#project-structure)
- [Running locally](#running-locally)
- [Screenshots](#screenshots)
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

```mermaid
flowchart TD
    User([Browser]) -->|HTTPS| FE["Frontend — nginx<br/>serves React SPA +<br/>reverse-proxies /api and /graphql"]
    FE -->|REST + GraphQL, JWT| API["ASP.NET Core API<br/>REST controllers + GraphQL (HotChocolate)<br/>JWT auth · RBAC · audit log"]
    API -->|EF Core| OPDB[("SQLite (operational)<br/>taskflow.db")]
    API -->|writes| EV["ActivityEvents<br/>(append-only audit log)"]
    EV -.->|reads| ETL["Python ETL<br/>pandas (batch job)"]
    OPDB -.->|reads| ETL
    ETL -->|builds| ANDB[("SQLite (analytics)<br/>analytics.db")]
    ANDB -->|reads| API
    API -->|/api/analytics/*| DASH["Analytics dashboard<br/>(MUI X Charts)"]

    subgraph Packaging & deploy
        DOCKER["Docker + docker-compose<br/>(local full stack)"]
        AKS["AKS via ACR<br/>Azure Pipelines CI/CD (k8s/)"]
    end
```

Operational data uses **SQLite by default** (dev, Docker, and the AKS demo); the API also supports
**Azure SQL** via `Database:Provider=SqlServer` for production. See [`PLAN.md`](PLAN.md) for the full
architecture, data model, API surface, and milestone roadmap.

## Tech stack
| Layer | Technology |
|---|---|
| Frontend | React 19 + TypeScript (Vite), React Query, MUI |
| Backend | ASP.NET Core (.NET 10) Web API — REST + GraphQL (HotChocolate) |
| Database | SQLite by default (dev/Docker/AKS); Azure SQL supported via config, all through EF Core |
| Auth | JWT bearer tokens, role-based access control |
| Data pipeline | Python 3.13+ + pandas + SQLAlchemy |
| Containers | Docker, docker-compose |
| CI/CD | Azure DevOps Pipelines |
| Cloud | Azure Container Registry, AKS (Kubernetes manifests in `k8s/`) |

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
dotnet run --project TaskFlow.Api          # listens on http://localhost:5177 (dev profile)
# Swagger UI:  http://localhost:5177/swagger
# Projects:    http://localhost:5177/api/projects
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

### Frontend (available now)
A React 19 + TypeScript (Vite) single-page app: JWT login, a Kanban board with drag-and-drop
(plus an accessible status-dropdown fallback), task detail with comments, and a "My Tasks" view.
Data is fetched with React Query, and the UI is permission-aware (it hides controls a role can't
use — the server still enforces the rules independently).

Run the API first (its default dev profile listens on `http://localhost:5177`, which the API's
CORS policy and the frontend's `.env` both expect):

```bash
# terminal 1 — API on port 5177
cd backend
dotnet run --project TaskFlow.Api

# terminal 2 — frontend dev server on port 5173
cd frontend
npm install        # first time only
npm run dev        # open http://localhost:5173
```

The login screen has one-click **demo account** buttons for the four seeded roles. To point the
app at a different API URL, copy `frontend/.env.example` to `frontend/.env` and set `VITE_API_URL`.

### GraphQL API (available now)
Alongside REST, the API serves a **read-only GraphQL** endpoint at `/graphql` (HotChocolate). It
uses the same JWT — send `Authorization: Bearer <token>` — and the same read policy (Viewer and
above). In Development, opening `http://localhost:5177/graphql` in a browser loads the Nitro IDE
(set the `Authorization` header there to run queries).

The point of GraphQL here is one **nested query** that fetches in a single request what REST needs
several calls for — and, because each resolver returns an `IQueryable` that HotChocolate projects,
it compiles to a **single SQL query**:

```graphql
{
  project(id: "<project-id>") {
    name
    owner { name }
    tasks {
      title
      status
      assignee { name }
      comments { body author { name } }
    }
  }
}
```

Writes stay on REST, where validation and audit logging live in the service layer. Note the
GraphQL schema uses idiomatic enum values (`TODO`, `IN_PROGRESS`, …), distinct from REST's
PascalCase strings — the two are independent API surfaces. Sensitive fields (e.g. a user's password
hash) are excluded from the schema entirely.

### Analytics pipeline & dashboard (available now)
Analytics are **precomputed by a Python ETL job**, not queried live — modeling the separation of
transactional and analytical workloads. `etl/pipeline.py` reads the operational database (the
append-only `ActivityEvents` log plus the current tables) and writes fact/aggregate tables to a
separate `analytics.db`; the API serves them at `GET /api/analytics/{throughput,cycle-time,workload}`
(Manager/Admin only), and the frontend renders them on the **Analytics** page (MUI X Charts) with a
"data as of" timestamp.

```bash
cd etl
python -m venv .venv && .venv/Scripts/activate    # source .venv/bin/activate on macOS/Linux
pip install -r requirements.txt
python seed_data.py     # optional: weeks of synthetic history so the charts show trends
python pipeline.py      # build analytics.db
```
Until the ETL runs, the endpoints and dashboard degrade gracefully to an empty state. See
[`etl/README.md`](etl/README.md) for details.

### Run with Docker (full stack, one command)
Each service has a Dockerfile and the whole stack is orchestrated by `docker-compose.yml` — no local
.NET/Node/Python needed, just Docker.

```bash
docker compose up --build
```
- App (React SPA): **http://localhost:8080**
- Swagger (API): **http://localhost:5177/swagger**

The frontend container is nginx: it serves the built SPA and **reverse-proxies** `/api` and
`/graphql` to the API container, so the browser uses a single origin (no CORS). The API keeps its
SQLite databases on a named volume (`taskflow-data`) and seeds itself on first start.

The **ETL** is an on-demand job (compose `tools` profile). With the stack running:
```bash
docker compose --profile tools run --rm etl seed_data.py   # optional: weeks of demo history
docker compose --profile tools run --rm etl                # build analytics.db (pipeline.py)
```
Then the Analytics dashboard (log in as `maya@taskflow.dev`) shows the trends. Tear down with
`docker compose down` (add `-v` to also drop the data volume).

> The compose stack runs the API in `Development` (so Swagger is available) and containers write to
> the volume as root — both are demo conveniences, not production settings.

### Deploy to Azure (CI/CD)
`azure-pipelines.yml` defines an Azure DevOps pipeline, and `k8s/` holds Kubernetes manifests
(kustomize) for AKS.

**Pipeline stages**
1. **Test** — parallel jobs: `dotnet test`, `pytest` (ETL), and the frontend `npm run lint` + build.
2. **BuildAndPush** — `az acr build` builds and pushes the three images (`taskflow-api`,
   `taskflow-frontend`, `taskflow-etl`) to Azure Container Registry.
3. **DeployToAKS** — sets each Deployment's image to the new tag (`kustomize edit set image`) and
   `kubectl apply -k k8s/`, then waits for the rollout.

It expects an Azure service connection, an ACR attached to the AKS cluster
(`az aks update --attach-acr`), a `taskflow-aks` environment (for approvals), and the
`acrName`/`aksResourceGroup`/`aksCluster`/… pipeline variables — see the comments at the top of the
file.

**Manual deploy (fallback, no pipeline)**
```bash
# build & push images to your ACR
az acr build -r <acr> -t taskflow-api:latest backend
az acr build -r <acr> -t taskflow-frontend:latest frontend
az acr build -r <acr> -t taskflow-etl:latest etl

# point the manifests at your registry, then apply
cd k8s && kustomize edit set image \
  taskflow-api=<acr>.azurecr.io/taskflow-api:latest \
  taskflow-frontend=<acr>.azurecr.io/taskflow-frontend:latest \
  taskflow-etl=<acr>.azurecr.io/taskflow-etl:latest && cd ..
kubectl apply -k k8s/
```
The frontend is exposed via an Ingress (`ingressClassName: nginx`, host `taskflow.example.com` —
change it); it serves the SPA and proxies `/api` + `/graphql` to the `api` Service, so only the
frontend needs to be public. An hourly **CronJob** runs the ETL.

> **Honest scope.** These manifests are **validated offline** (`kubectl kustomize` + client dry-run),
> not deployed to a live cluster here. Operational + analytics data use **SQLite on a ReadWriteOnce
> PVC**, so the API runs a **single replica** (no horizontal scale/HA) and the ETL CronJob must share
> the API's node — the production path is **Azure SQL** for operational data (the app already supports
> `Database:Provider=SqlServer`). The committed JWT `Secret` is a dev placeholder; use **Azure Key
> Vault** (Secrets Store CSI) in production.

## Screenshots
Capture instructions and the (git-ignored) image folder live in
[`docs/screenshots/`](docs/screenshots/) — run the stack, seed the demo data, and grab the login,
board, task detail, and analytics views. Images aren't committed to keep the repo lightweight.

## Documentation
The docs below are written for a **non-technical audience** to demonstrate requirements-gathering
and user-centered design — not just code:
- [`docs/REQUIREMENTS.md`](docs/REQUIREMENTS.md) — plain-language requirements and scope.
- [`docs/PERSONAS.md`](docs/PERSONAS.md) — who the users are and what they need.
- [`docs/UX.md`](docs/UX.md) — design decisions plus the §4 heuristic evaluation and the changes it drove.

## Re-skinning for another domain
TaskFlow is intentionally domain-neutral. To re-target it (e.g. work orders for manufacturing,
care tasks for healthcare, trade tickets for fintech) you change **only**:
1. `docs/REQUIREMENTS.md` and `docs/PERSONAS.md` (the story), and
2. UI labels/terminology.

The data model, API, pipeline, and infrastructure stay the same.

## Project status
**All milestones complete.** Built incrementally (one milestone per commit) for a clean, demoable
history; see [`PLAN.md`](PLAN.md) for the roadmap.

| Milestone | Description | Status |
|---|---|---|
| M0 | Foundations & documentation | ✅ Done |
| M1 | Backend core (API, EF Core, CRUD) | ✅ Done |
| M2 | Auth, RBAC & audit logging | ✅ Done |
| M3 | React front end | ✅ Done |
| M4 | GraphQL endpoint | ✅ Done |
| M5 | Python ETL + analytics dashboard | ✅ Done |
| M6 | Containerization | ✅ Done |
| M7 | CI/CD + Azure deploy | ✅ Done |
| M8 | UX writeup & final polish | ✅ Done |

---
_TaskFlow is a personal portfolio project. Licensed under [MIT](LICENSE)._
