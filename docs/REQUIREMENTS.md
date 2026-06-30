# TaskFlow — Requirements

This document describes what TaskFlow does in plain language, written so a non-technical
stakeholder (a manager, a customer, a new team member) can read it and agree on scope before any
code is written. It demonstrates requirements-gathering and translating needs into a buildable
product.

---

## 1. Problem statement
Small teams struggle to see **what everyone is working on** and **whether work is actually
flowing**. Tasks live in spreadsheets, chat threads, and people's heads. Managers can't answer
basic questions: How much did we complete this week? What's stuck? Who is overloaded?

TaskFlow gives a team one shared place to organize work as projects and tasks, move that work
through a clear set of stages, and see simple analytics about how work is flowing — without
needing a heavyweight enterprise tool.

## 2. Goals (what success looks like)
- A team member can find, update, and complete their tasks in under a minute.
- A manager can see throughput and bottlenecks without asking anyone.
- Every change is traceable, so the team can trust the data and meet audit expectations.
- A new user understands the board within their first session, with no training.

## 3. Out of scope (deliberately, for v1)
To keep the project focused and honest, the following are **not** included in v1:
- Billing / payments.
- Real-time multi-user live cursors.
- Mobile native apps (the web app is responsive instead).
- Third-party integrations (Slack, email notifications) — noted as future work.

## 4. Users and roles
TaskFlow uses four roles. (Detailed personas are in [`PERSONAS.md`](PERSONAS.md).)

| Role | Can do |
|---|---|
| **Admin** | Everything, plus manage users and roles. |
| **Manager** | Create/edit projects, view analytics, assign work. |
| **Member** | Create and update tasks, comment, complete their own work. |
| **Viewer** | Read-only access to projects, tasks, and analytics. |

## 5. Functional requirements
Written as user stories ("As a ROLE, I want GOAL, so that BENEFIT").

### Projects
- As a **Manager**, I want to create a project with a name and description, so that related work
  is grouped together.
- As a **Member**, I want to see the projects I'm part of, so that I can find my work.

### Tasks
- As a **Member**, I want to create a task with a title, description, priority, assignee, and due
  date, so that work is captured with enough context to act on.
- As a **Member**, I want to move a task between stages (To Do → In Progress → In Review → Done),
  so that the board reflects reality.
- As a **Member**, I want to comment on a task, so that discussion stays attached to the work.
- As a **Viewer**, I want to read tasks and comments, so that I can stay informed without changing
  anything.

### Security & trust
- As an **Admin**, I want every change recorded with who/what/when, so that the history is
  auditable.
- As any user, I want to log in securely and only see what my role permits, so that data is
  protected.

### Analytics
- As a **Manager**, I want to see how many tasks were completed per day, so that I can track
  delivery.
- As a **Manager**, I want to see average cycle time (created → done), so that I can spot slowdowns.
- As a **Manager**, I want to see each person's open vs. completed workload, so that I can balance
  the team.

## 6. Non-functional requirements
- **Security:** authenticated access; role-based permissions; passwords never stored in plain
  text; an append-only audit trail. Designed to be credible in regulated/high-security settings.
- **Usability:** a first-time user can complete the core task (create and move a task) without
  instructions; clear empty, loading, and error states.
- **Performance:** common screens respond in under ~1 second on typical data volumes.
- **Maintainability:** layered backend, automated tests, and CI so changes are safe to ship.
- **Portability:** domain-neutral so the same system can be re-skinned for other industries.

## 7. Assumptions & constraints
- Teams are small-to-medium (analytics are computed in a nightly/scheduled batch, not real-time —
  a deliberate, explainable design choice).
- Hosted on Azure; local development runs the full stack in Docker at no cost.

## 8. Acceptance criteria (v1 "done")
- A user can register, log in, and is limited by their role.
- Projects and tasks support full create/read/update/delete.
- Tasks move across all four stages and persist.
- Every mutation writes an audit/activity record.
- The analytics dashboard shows throughput, cycle time, and workload from pipeline-built tables.
- The core flow is usability-tested with findings documented in [`UX.md`](UX.md).
