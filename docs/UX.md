# TaskFlow — UX & Usability

This document records the design thinking behind TaskFlow and the usability testing used to refine
it. It demonstrates user-centered design: starting from user needs, making deliberate design
decisions, testing them with real people, and iterating based on what was learned.

> **Living document.** The design decisions below are committed now. The usability-test findings
> in §4 are filled in during **M8** after the UI is built; the structure and method are defined
> up front so testing is intentional, not an afterthought.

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

## 4. Usability testing (method now, findings in M8)

### 4.1 Method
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

### 4.3 Findings & iterations
> _To be completed in M8._ Each finding will be recorded as:
> **Observation → Severity → Change made → Result on retest.**

| # | Observation | Severity | Change made | Result |
|---|---|---|---|---|
| _e.g._ | _Users looked for "+" in the board column, not the top bar_ | _Medium_ | _Moved "Add task" into each column header_ | _3/3 found it on retest_ |
| | _(pending M8)_ | | | |

### 4.4 Reflection (template for M8)
A short paragraph on what the testing changed about the product and what you'd test next — this is
the story you tell in interviews about turning **customer feedback into iteratively refined
interfaces**.
