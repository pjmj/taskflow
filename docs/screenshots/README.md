# Screenshots

Placeholder for UI screenshots referenced from the top-level README. Actual `.png` files are
**git-ignored** (see `.gitignore`) to keep the repo lightweight — capture them locally when you need
them for a portfolio write-up or PR.

## How to capture
1. Start the full stack and seed demo data so the analytics charts have trends:
   ```bash
   docker compose up --build -d
   docker compose --profile tools run --rm etl seed_data.py   # demo history
   docker compose --profile tools run --rm etl                # build analytics.db
   ```
   (Or run the API + `npm run dev` locally per the README.)
2. Open http://localhost:8080 and log in as `maya@taskflow.dev` / `Password123!` (Manager — sees
   Analytics).
3. Capture at a 1440px-wide viewport and save into this folder with these names:

| File | View |
|---|---|
| `login.png` | Login screen (with the demo-account buttons) |
| `board.png` | A project's Kanban board (ideally mid-drag) |
| `task-detail.png` | Task detail dialog with the comment thread |
| `analytics.png` | Analytics dashboard (throughput / cycle time / workload) |

4. Reference them from the README as needed, e.g. `![Board](docs/screenshots/board.png)`.
