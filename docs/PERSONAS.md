# TaskFlow — User Personas

Personas keep design decisions grounded in real user needs rather than assumptions. Each persona
below has goals, frustrations, and a representative scenario. These directly informed the
requirements in [`REQUIREMENTS.md`](REQUIREMENTS.md) and the design choices in [`UX.md`](UX.md).

---

## Persona 1 — Maya, the Team Lead (Manager)
**Role in TaskFlow:** Manager
**Context:** Leads a 6-person team delivering internal tools. Spends her day in meetings and
needs answers at a glance.

**Goals**
- Know what's in flight and what's blocked without interrupting people.
- Report delivery progress to her own boss with real numbers.
- Balance workload so nobody is overloaded or idle.

**Frustrations**
- Status updates are scattered across chat and spreadsheets.
- She wastes time manually counting "what got done this week."

**Scenario**
> It's Monday. Maya opens the analytics dashboard, sees throughput dipped last week and one
> teammate has twice the open tasks of everyone else. She reassigns two tasks in under a minute
> and moves on — no status meeting required.

**What this means for the product:** the dashboard must surface throughput, cycle time, and
per-person workload immediately, and reassigning a task must be fast.

---

## Persona 2 — Devon, the Individual Contributor (Member)
**Role in TaskFlow:** Member
**Context:** A developer who lives in his tools and resents clunky process software.

**Goals**
- See *only* his tasks, prioritized, and update them with minimal clicks.
- Capture enough context on a task that he doesn't have to re-ask later.

**Frustrations**
- Tools that take 10 clicks to move a task one step.
- Losing discussion because it happened in a side channel.

**Scenario**
> Devon finishes a feature, drags the task to "In Review," and @-references a question in the
> comments. The context stays with the task, so when he picks it back up Thursday, everything he
> needs is right there.

**What this means for the product:** moving a task and commenting must be near-frictionless;
a "my tasks" view matters; clear loading/empty/error states so he always trusts the UI.

---

## Persona 3 — Priya, the Auditor / Compliance Reviewer (Viewer)
**Role in TaskFlow:** Viewer
**Context:** Reviews how work was handled for compliance in a regulated environment. Does not
change data — she verifies it.

**Goals**
- Confirm that changes are traceable: who changed what, and when.
- Read project/task history without any ability to alter it.

**Frustrations**
- Systems where history can be edited or where there's no reliable trail.

**Scenario**
> Priya needs to confirm a task's lifecycle for an audit. She opens its history and sees every
> status change and comment with timestamps and actors — nothing missing, nothing editable.

**What this means for the product:** read-only access must be strictly enforced by role, and the
audit/activity log must be append-only and complete. This persona is why TaskFlow is credible for
**regulated/high-security** environments.

---

## Persona 4 — Sam, the Administrator (Admin)
**Role in TaskFlow:** Admin
**Context:** Owns the tool for the organization; onboards/offboards people and sets permissions.

**Goals**
- Add users and assign the correct role quickly.
- Trust that permissions are enforced everywhere, not just hidden in the UI.

**Frustrations**
- Permission systems that look right but leak access through the API.

**Scenario**
> A new hire joins. Sam creates their account as a Member; they immediately see their projects and
> nothing they shouldn't. When someone leaves, Sam revokes access and the audit log preserves
> their past activity.

**What this means for the product:** role checks must be enforced server-side on every endpoint,
and removing a user must not erase historical records.

---

## How personas map to roles
| Persona | Role | Primary need the product must satisfy |
|---|---|---|
| Maya | Manager | At-a-glance analytics + fast reassignment |
| Devon | Member | Frictionless task updates + context retention |
| Priya | Viewer | Strict read-only + complete, append-only audit trail |
| Sam | Admin | Server-enforced permissions + safe user lifecycle |
