# TaskFlow — Frontend

React 18 + TypeScript (Vite) single-page app for the TaskFlow platform.

## Features (M3)
- JWT login with one-click demo accounts for the four seeded roles.
- Projects list and a **Kanban board** (columns by status) with drag-and-drop powered by
  [`@dnd-kit`](https://dndkit.com/), plus an accessible status-dropdown fallback.
- Task detail dialog: edit fields and a comment thread.
- **My Tasks** view aggregating everything assigned to you across projects.
- Data layer with [React Query](https://tanstack.com/query); every view renders explicit
  loading / empty / error states.
- Permission-aware UI (via the user's role) — the server enforces the same rules independently.

## Stack
- [MUI](https://mui.com/) component library
- [React Query](https://tanstack.com/query) for server state
- [React Router](https://reactrouter.com/) for routing
- [axios](https://axios-http.com/) API client with a JWT interceptor

## Develop
```bash
npm install
npm run dev      # http://localhost:5173
```
The API must be running (default `http://localhost:5177`). Set a different base URL by copying
`.env.example` to `.env` and editing `VITE_API_URL`.

## Scripts
| Command | What it does |
|---|---|
| `npm run dev` | Start the Vite dev server |
| `npm run build` | Type-check (`tsc -b`) and build for production |
| `npm run lint` | Lint with oxlint |
| `npm run preview` | Preview the production build |

See the repository [`README.md`](../README.md) for the full-stack run instructions and roles.
