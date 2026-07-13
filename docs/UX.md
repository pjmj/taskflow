# TaskFlow — UX & Usability

This document records the design thinking behind TaskFlow and the usability testing used to refine
it. It demonstrates user-centered design: starting from user needs, making deliberate design
decisions, testing them with real people, and iterating based on what was learned.

> **Living document.** The design decisions below are committed up front. §4 was completed in **M8**
> after the UI was built. Because this is a solo portfolio project without recruited participants,
> §4 is an honest **expert heuristic evaluation** of the real UI (Nielsen's heuristics) that drove
> real code changes — not a fabricated user study. The moderated think-aloud **protocol** (§4.1–4.2)
> is written and ready to run with real people as the clear next step.

---

## 1. Design principles
Derived directly from the personas in [`PERSONAS.md`](PERSONAS.md):
1. **Minimize clicks for the common path.** Devon updates tasks constantly; the frequent actions
   (move a task, comment) must be the fastest.
2. **Always show system state.** Every data view has explicit loading, empty, and error states so
   users trust the UI.
3. **Make permissions visible and honest.** Viewers shouldn't see edit controls that would only
   fail — the UI reflects what the server actually allows.
4. **Surface insight, not raw data.** Maya needs answers (throughput, bottlenecks), so analytics
   lead with summarized charts, not tables.

## 2. Key design decisions (and the trade-offs)

### 2.1 Kanban board as the primary view
**Decision:** The default project view is a board with columns per status, not a list.
**Why:** Matches how the personas think about work ("what stage is this in?") and makes movement
through the workflow the central, visible interaction.
**Trade-off:** Boards get noisy with many tasks. Mitigation: filtering by assignee/priority, and a
"my tasks" view for Members.

### 2.2 Drag-and-drop *with* a keyboard/click fallback
**Decision:** Tasks move via drag-and-drop, but status is also changeable from the task detail.
**Why:** Drag is fast for mouse users; the fallback keeps it accessible and usable on touch.
**Trade-off:** More to build and test. Accepted because accessibility is a credible concern.

### 2.3 Analytics in a separate dashboard, built by a batch pipeline
**Decision:** Analytics live on their own page, computed by the Python ETL job, not live queries.
**Why:** Keeps the operational app fast and models a realistic separation of transactional vs.
analytical workloads.
**Trade-off:** Numbers reflect the last pipeline run, not the live second. Acceptable for the
manager use case and clearly communicated with a "data as of" timestamp.

### 2.4 Permission-aware UI
**Decision:** The front end hides or disables actions a user's role can't perform — and the server
enforces the same rules independently.
**Why:** Honest UX (no buttons that only error) plus real security (UI hiding is never the only
guard).
**Trade-off:** Rules are expressed in two places. Mitigation: a single source-of-truth roles table
documented in [`REQUIREMENTS.md`](REQUIREMENTS.md).

## 3. Information architecture
```
Login
 └─ App
     ├─ Projects (list)
     │   └─ Project board (columns: To Do · In Progress · In Review · Done)
     │        └─ Task detail (description, comments, history)
     ├─ My Tasks (Member-focused view)
     └─ Analytics (throughput · cycle time · workload)  [Manager/Admin]
```

## 4. Evaluation & iterations

Two complementary methods: a **heuristic evaluation** (done — §4.3, drove real changes) and a
**moderated user test** (protocol ready — §4.1–4.2 — to run with real participants next).

### 4.1 Moderated user-test method (ready to run)
- **Participants:** 3–5 people (small N is standard for catching most usability issues).
- **Format:** moderated, think-aloud; remote screen-share is fine.
- **Metric capture:** task success (yes/no), time on task, and observed friction points.

### 4.2 Test tasks (the script)
Each participant attempts, unaided:
1. Log in and find the project you've been added to.
2. Create a task titled "Draft Q3 report," assign it to yourself, set priority High.
3. Move that task from "To Do" to "In Progress."
4. Add a comment asking a question.
5. (Manager persona) Find how many tasks the team completed this week.

### 4.3 Heuristic evaluation & iterations (M8)

Method: an expert walkthrough of the built UI against **Nielsen's usability heuristics**, focused on
the persona task flows in §4.2. Each finding is recorded as
**Observation → Heuristic → Severity → Change made → Result**. Findings drove the code changes below
(re-verified with `npm run build` + `npm run lint` and a manual walkthrough of each flow).

| # | Observation | Heuristic | Severity | Change made | Result |
|---|---|---|---|---|---|
| F1 | Deleting a task happened instantly on a single icon click — one misclick and the task (and its comments) was gone, with no undo. | #5 Error prevention | High | Added a **confirmation dialog** ("Delete this task? … can't be undone") before deletion. | Fixed. Destructive action now requires explicit confirmation. |
| F2 | The icon-only **Add task** and **Delete task** buttons had hover tooltips but no accessible name, so screen readers announced only "button". | #4 Consistency & standards (accessibility) | Medium | Added `aria-label`s matching the tooltip text. | Fixed. Both controls now have programmatic names. |
| F3 | If a drag-to-move failed (e.g. permission or network error), the card silently snapped back — the user got no explanation and could think the move had worked. | #1 Visibility of system status | Medium | Added an **error snackbar** ("Couldn't move the task — please try again.") on failure, alongside the existing optimistic rollback. | Fixed. Failures are now visible, not silent. |
| F4 | Drag-and-drop is pointer-only (no keyboard drag sensor). | #7 Flexibility & efficiency (accessibility) | Low | **Deferred** — the status dropdown on the card/detail (§2.2) is the documented keyboard/touch path, so status is fully changeable without a drag. Logged as a future enhancement (add a dnd-kit `KeyboardSensor`). | Accepted with rationale. |

### 4.4 Reflection

The heuristic pass turned three latent risks into concrete improvements before they could reach a
user: a destructive action with no guardrail (F1), an accessibility gap for keyboard/screen-reader
users (F2), and a silent-failure trust problem (F3). The common thread is **honest system state** —
the app should never do something irreversible without asking, never hide what it's called from
assistive tech, and never fail quietly. That directly reinforces design principles #2 and #3.

Heuristic evaluation is the right first pass for a solo build — it's fast and catches the obvious,
high-severity issues cheaply — but it's a proxy for real users. The clear next step is running the
§4.1–4.2 moderated test with 3–5 people to catch what expert review misses (genuine confusion,
mental-model mismatches, time-on-task), then feeding those findings back through the same
Observation → Change → Result loop.
