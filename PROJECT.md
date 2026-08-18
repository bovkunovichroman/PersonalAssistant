# Task Planner — Full Project Description

A single-user, self-hosted task planner with a Telegram-inspired interface. It ships as three
containers (PostgreSQL, ASP.NET Core API, Nginx-served React SPA), is protected by a master PIN,
and installs on iOS as a PWA.

This document is the reference for both humans and AI agents working on the repository: it
describes what exists, where it lives, why it is built that way, and how to run and extend it.

---

## 1. At a glance

| Aspect | Choice |
| --- | --- |
| Backend | ASP.NET Core 8 Web API (C#), controller-based |
| ORM / DB | EF Core 8 + Npgsql, PostgreSQL 16 (compatible with 15) |
| Frontend | React 18, Vite 5, TypeScript (strict), Tailwind CSS 3 |
| Server state | TanStack Query v5 |
| Client state | Zustand |
| Drag & drop | `@dnd-kit/core` + `@dnd-kit/sortable` |
| i18n | `react-i18next`, Russian + English, full parity (111 keys each) |
| Dates | `date-fns` with `ru` / `enUS` locales |
| Icons | `lucide-react` |
| PWA | `vite-plugin-pwa` (Workbox `generateSW`), standalone display, iOS meta tags |
| Auth | Master PIN → BCrypt hash → HS256 JWT, 30-day lifetime |
| Packaging | Docker Compose, two multi-stage Dockerfiles, Nginx reverse proxy |

Design constraints that shaped the code:

- **Single user.** There is no user table, no registration, no per-user scoping. One `UserSettings`
  row holds the PIN hash and preferences. Adding multi-user support means adding a `UserId` foreign
  key to `TaskItem`/`Tag` and scoping every query — it is not a drop-in change.
- **Phone first.** Every layout decision assumes a 390 px viewport with notch and home indicator;
  the desktop layout is the widened version of the same tree, not a separate one.
- **Offline is not promised.** The service worker precaches the app shell but never caches `/api/`
  responses — a stale board is worse than a spinner.

---

## 2. Repository layout

```
.
├── docker-compose.yml           # postgres_db + backend_api + frontend_app
├── .env.example                 # APP_PORT, POSTGRES_*, JWT_KEY, ASPNETCORE_ENVIRONMENT
├── README.md                    # quick start (Russian)
├── PROJECT.md                   # this document
├── backend/
│   ├── Dockerfile               # sdk:8.0 build → aspnet:8.0 runtime, non-root ($APP_UID)
│   ├── TaskPlanner.sln
│   └── TaskPlanner.Api/
│       ├── Program.cs           # DI, JWT, CORS, Swagger, startup migrations with retry
│       ├── Models/              # TaskItem, Tag, TaskTag, UserSettings, TaskStatus, TaskPriority
│       ├── Data/
│       │   ├── PlannerDbContext.cs
│       │   └── Migrations/      # InitialCreate + model snapshot (hand-written, verified by build)
│       ├── Dtos/                # request/response contracts + validation attributes
│       ├── Services/            # ITokenService, ILoginThrottle, JwtOptions
│       └── Controllers/         # AuthController, TasksController, TagsController, SettingsController
└── frontend/
    ├── Dockerfile               # node:20 build → nginx:1.27-alpine runtime
    ├── nginx.conf               # SPA fallback, /api/ → backend_api:8080, cache headers
    ├── vite.config.ts           # PWA manifest/workbox, dev proxy, @ alias
    ├── tailwind.config.js       # palette bound to CSS variables
    ├── scripts/generate-icons.mjs  # dependency-free PNG icon generator
    ├── public/                  # favicon.svg + generated PNG icons
    └── src/
        ├── main.tsx             # React root, QueryClient, service-worker registration
        ├── App.tsx              # auth gate: setup → login → locked → AppShell
        ├── types.ts             # shared TypeScript contracts (mirror of the DTOs)
        ├── index.css            # Tailwind layers, CSS variables, safe-area helpers
        ├── api/                 # client.ts (fetch wrapper), endpoints.ts (typed calls)
        ├── store/               # authStore.ts (session), uiStore.ts (view/filter/editor)
        ├── hooks/               # useTasks, useTags, useSettings, useTheme, useAutoLock, useDebouncedValue
        ├── i18n/                # index.ts + ru.json + en.json
        ├── lib/                 # utils.ts (dates, colours, markdown→text), Markdown.tsx, haptics.ts
        └── components/
            ├── auth/PinLock.tsx
            ├── layout/          # AppShell, Header, FilterTabs, BottomNav
            ├── tasks/           # TaskList, TaskRow, TaskEditorDrawer, TaskActionsSheet, Badges
            ├── kanban/          # KanbanBoard, KanbanColumn, KanbanCard
            ├── settings/SettingsSheet.tsx
            └── ui/              # Drawer, ConfirmDialog, Segmented, Spinner
```

---

## 3. Data model

All timestamps are `timestamp with time zone` and always UTC. Npgsql rejects non-UTC `DateTime`
values for this type, so any incoming `dueDate` is normalised with `ToUniversalTime()` before it is
stored (`TasksController.Normalize`).

### `Tasks`

| Column | Type | Notes |
| --- | --- | --- |
| `Id` | `uuid` PK | generated client-side (`Guid.NewGuid()`) |
| `Title` | `varchar(300)` | required, trimmed |
| `Description` | `varchar(20000)?` | Markdown source; empty strings are stored as `NULL` |
| `IsPinned` | `boolean` | indexed |
| `Status` | `int` | `0 Todo`, `1 InProgress`, `2 Done`; indexed |
| `Priority` | `int` | `0 Low`, `1 Medium`, `2 High`, `3 Urgent` |
| `DueDate` | `timestamptz?` | indexed |
| `SortOrder` | `double precision` | Kanban position inside its column, ascending |
| `CompletedAt` | `timestamptz?` | set when status becomes `Done`, cleared when it leaves `Done` |
| `CreatedAt` / `UpdatedAt` | `timestamptz` | server-managed |

### `Tags`

| Column | Type | Notes |
| --- | --- | --- |
| `Id` | `uuid` PK | |
| `Name` | `varchar(60)` | unique index |
| `ColorHex` | `varchar(9)` | validated against `^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6})$` |
| `CreatedAt` | `timestamptz` | |

### `TaskTags`

Join table with composite key `(TaskId, TagId)`; both foreign keys cascade on delete, so removing a
task or a tag cleans up the links automatically. A secondary index on `TagId` supports tag filtering.

### `UserSettings`

Single row. `PinHash` (BCrypt), `Language` (`ru` | `en`), `Theme` (`dark` | `light`),
`AutoLockMinutes` (`0` disables), `CreatedAt`, `UpdatedAt`.

### Migrations

`Data/Migrations/20260101000000_InitialCreate.cs` plus a model snapshot. They were written by hand
(the machine that produced them had no `dotnet-ef` for .NET 8) and verified by a successful
`dotnet build` and by applying cleanly to an empty database. `dotnet ef migrations add <Name>` works
normally from here because the snapshot is present.

Migrations are applied at startup by `ApplyMigrationsAsync` in `Program.cs`: up to 12 attempts,
3 seconds apart, so the API survives being started before PostgreSQL is ready.

---

## 4. HTTP API

Base path `/api`. JSON, camelCase. Enums are serialised as **strings** (`"InProgress"`, `"Urgent"`)
via `JsonStringEnumConverter`; query parameters accept both names and numbers. Errors use
`ProblemDetails` (`title` carries the message the UI shows).

Everything except `/api/auth/status`, `/api/auth/setup`, `/api/auth/login` and `/health` requires
`Authorization: Bearer <token>`.

### Auth

| Method | Path | Body | Result |
| --- | --- | --- | --- |
| `GET` | `/api/auth/status` | — | `{ "isConfigured": bool }` |
| `POST` | `/api/auth/setup` | `{ "pin": "1234" }` | `AuthResponse`; `409` if a PIN already exists |
| `POST` | `/api/auth/login` | `{ "pin": "1234" }` | `AuthResponse`; `401` wrong PIN; `429` + `Retry-After` when locked |
| `POST` | `/api/auth/change-pin` | `{ "currentPin", "newPin" }` | `AuthResponse` |

`AuthResponse` = `{ token, expiresAt, settings: { language, theme, autoLockMinutes } }`.
PIN format is enforced server-side: `^\d{4,6}$`.

**Brute-force protection** (`LoginThrottle`, in-memory, keyed by remote IP): 5 failures inside a
15-minute window lock that IP for 5 minutes; locked requests return `429` before any hash
comparison and do not extend the counter. Restarting the API clears the state.

### Tasks

| Method | Path | Purpose |
| --- | --- | --- |
| `GET` | `/api/tasks` | list; filters below |
| `GET` | `/api/tasks/{id}` | single task |
| `POST` | `/api/tasks` | create |
| `PUT` | `/api/tasks/{id}` | full update (including tag set) |
| `PATCH` | `/api/tasks/{id}/status` | `{ status, sortOrder? }` — the drag-and-drop endpoint |
| `PATCH` | `/api/tasks/{id}/pin` | toggle pin |
| `POST` | `/api/tasks/{id}/duplicate` | copy (lands in `Todo`, keeps tags/priority/due date) |
| `DELETE` | `/api/tasks/{id}` | delete |

`GET /api/tasks` query parameters:

- `view` — `all` (default) · `today` · `upcoming` · `pinned` · `completed`
- `status`, `priority` — exact match
- `tagId` — tasks carrying that tag
- `search` — case-insensitive `ILIKE` over title, description **and tag names**; `%`, `_` and `\`
  in the term are escaped
- `tzOffsetMinutes` — client offset from UTC (`-new Date().getTimezoneOffset()`), clamped to
  ±840, used to compute the local calendar day

`view=today` deliberately includes **overdue and still open** tasks (`DueDate < end of local today`
and status ≠ `Done`), because a planner that hides what you missed is worse than useless.
`view=upcoming` is everything due after today that is not done.

Ordering: pinned first, then `SortOrder`, then due date (PostgreSQL puts `NULL`s last on ascending),
then priority descending, then newest first.

Task payload (`SaveTaskRequest`): `title`, `description?`, `isPinned`, `status`, `priority`,
`dueDate?` (ISO 8601), `tagIds: string[]`. Unknown tag ids produce `400`.

### Tags & settings

`GET/POST /api/tags`, `PUT/DELETE /api/tags/{id}` — duplicate names return `409`.
`GET/PUT /api/settings` — `PUT` accepts any subset of `{ language, theme, autoLockMinutes }`.

`GET /health` → `{ "status": "ok" }`, anonymous, used by the Nginx passthrough and container checks.

---

## 5. Authentication and session flow

1. On boot the SPA calls `GET /api/auth/status`.
2. `isConfigured === false` → `PinLock mode="setup"`: enter a PIN, repeat it, `POST /auth/setup`.
3. Otherwise, no stored token → `PinLock mode="login"`.
4. The token and its expiry go to `localStorage` (`planner.token`, `planner.token.expiresAt`);
   an expired token is dropped on read.
5. `useAutoLock` watches `pointerdown/keydown/touchstart/wheel`, checks every 15 s, and also
   re-checks on `visibilitychange` — a backgrounded PWA has throttled timers, so returning to the
   app after the timeout still locks it. Locking keeps the token and shows `PinLock mode="locked"`.
6. Any `401` from the API (except on the PIN screens, which pass `skipAuthRedirect`) clears the
   session through the handler registered in `App.tsx`.

Trade-off worth knowing: the token lives in `localStorage`, not an httpOnly cookie. For a
single-user SPA that is also served cross-origin in dev, the cookie ceremony buys little; if the app
is ever exposed publicly with untrusted content, revisit this.

---

## 6. Frontend architecture

**State split.** TanStack Query owns everything that comes from the server (tasks, tags, settings);
Zustand owns everything that does not (view mode, active filter, search text, tag filter, theme,
editor/drawer state). There is no third place where server data is copied into component state.

**Query keys.** `['tasks', query]` for lists, `['tags']`, `['settings']`, `['auth-status']`.
Mutations that change task shape invalidate the `['tasks']` prefix, which covers every filter
combination currently in cache.

**Optimistic updates.** Status change, pin toggle and delete patch every cached task list
immediately, keep the snapshots, roll back on error and invalidate on settle (`useTasks.ts`).
This is what makes drag-and-drop feel instant.

**Kanban ordering.** Columns are grouped from the same task list and sorted by `sortOrder`. On drop,
`computeSortOrder` picks the midpoint between the two new neighbours (`first - 1` at the top,
`last + 1` at the bottom, `0` for an empty column), so a move writes exactly one row and never
renumbers the column. Doubles give ample precision; if a column were re-split thousands of times in
the same gap, a compaction pass would be needed — not a concern at personal scale.

**Sensors.** `PointerSensor` with a 6 px activation distance for mouse, `TouchSensor` with a 180 ms
hold for fingers (so vertical scrolling still works), `KeyboardSensor` for accessibility. Cards
expose a dedicated drag handle marked `touch-none`; the rest of the card stays tappable.

**Theming.** `index.css` defines the Telegram palette as `R G B` channel triplets on `:root` and
`.dark`; `tailwind.config.js` maps them through `rgb(var(--c-…) / <alpha-value>)`. Result: one class
on `<html>` switches the whole palette and Tailwind opacity modifiers (`bg-accent/10`) still work.
`useTheme` also updates the `theme-color` meta tag, which is what colours the iOS status bar.

**Mobile specifics.** `100dvh` instead of `100vh`; `safe-top` / `safe-bottom` / `safe-x` helpers wrap
`env(safe-area-inset-*)`; inputs are 16 px so iOS Safari does not zoom on focus; the bottom bar
carries the view switch, settings and a centred floating "+"; Kanban columns are `85vw` with
scroll-snap so the next column peeks.

**Markdown.** `lib/Markdown.tsx` is a small renderer that builds React nodes directly — never
`dangerouslySetInnerHTML` — supporting headings, lists (including `[ ]`/`[x]`), quotes, fenced code
and inline bold/italic/code/strikethrough/links; only `http(s)` and `mailto` links are rendered as
anchors. The task editor has an Edit/Preview toggle, and list rows show a syntax-stripped one-line
preview via `markdownToPlainText`.

**i18n.** `ru.json` and `en.json` are key-for-key identical. Language is stored server-side and
mirrored to `localStorage` for instant paint; `document.documentElement.lang` follows it. Status and
priority labels are looked up dynamically (`t('status.' + status)`), so new enum members need
entries in both files.

**PWA.** `registerType: 'autoUpdate'`, precache of the built shell, `NetworkOnly` for `/api/`,
manifest with 192/512/maskable icons plus an Apple touch icon. Icons are generated by
`scripts/generate-icons.mjs`, a zero-dependency PNG encoder (zlib + CRC32 + supersampled drawing),
so no binary assets are committed.

---

## 7. Running the project

### Docker (intended path)

```bash
cp .env.example .env      # then set JWT_KEY to 32+ random chars, e.g. openssl rand -base64 48
docker compose up --build
```

App on `http://localhost:${APP_PORT:-8080}`; Nginx proxies `/api/` to `backend_api:8080`, so the
browser is always same-origin. Postgres data lives in the `postgres_data` volume.

### Local development

Requires .NET SDK 8, Node 18+ and a reachable PostgreSQL.

```bash
cd backend/TaskPlanner.Api && dotnet run        # http://localhost:8080, Swagger at /swagger
cd frontend && npm install && npm run dev       # http://localhost:5173, proxies /api to :8080
```

Configuration comes from environment variables (double underscore = nesting):

| Variable | Meaning |
| --- | --- |
| `ConnectionStrings__Default` | Npgsql connection string |
| `Jwt__Key` | HS256 secret, **required in Production**, ≥ 32 chars; a throwaway dev key is substituted in Development |
| `Jwt__Issuer` / `Jwt__Audience` / `Jwt__ExpiryDays` | token claims and lifetime (defaults `TaskPlanner` / `TaskPlannerApp` / `30`) |
| `Cors__AllowedOrigins__0…` | explicit origins; empty means allow-any, which is safe only behind the bundled proxy |
| `ASPNETCORE_ENVIRONMENT` | `Development` enables Swagger and the dev CORS list |

Database bootstrap for a local instance:

```sql
CREATE ROLE planner LOGIN PASSWORD 'planner';
CREATE DATABASE taskplanner OWNER planner;
```

---

## 8. Verification status

Verified by running the real stack against PostgreSQL 15:

- `dotnet build -c Release` — 0 errors, 0 warnings.
- `npm run build` — `tsc --noEmit` clean, Vite production bundle ≈ 121 kB gzip, service worker
  generated with 15 precached entries.
- Startup migrations applied to an empty database (`Tasks`, `Tags`, `TaskTags`, `UserSettings`,
  `__EFMigrationsHistory`).
- Auth: setup, login, wrong PIN → `401`, six rapid attempts → `429` with a localised
  "Try again in Ns" message.
- CRUD, tags, duplicate, delete; Cyrillic round-trip; case-insensitive search including tag names.
- `view=today` / `upcoming` with a client timezone offset.
- Kanban drag-and-drop in a real browser: card moved between columns and landed between two
  neighbours, persisted as `sortOrder = -1.5` between `-2` and `-1`.
- Editor with Markdown preview; light/dark themes; RU/EN; 390 px mobile layout with bottom bar and
  snap-scrolling columns; session survives reload.

Not covered: automated test suites (there are none yet), iOS Safari on a physical device, and
`docker compose up` on a machine with Docker installed.

---

## 9. Conventions for contributors and AI agents

- **Contracts first.** `src/types.ts` mirrors the DTOs. Changing a DTO means changing that file and
  the affected hooks in the same commit.
- **New enum member** → C# enum, both i18n files, and any `TASK_STATUSES` / `TASK_PRIORITIES` array
  in `types.ts`.
- **Server owns time.** Never write `CreatedAt`/`UpdatedAt`/`CompletedAt` from the client. Send ISO
  strings for `dueDate`; the API normalises to UTC.
- **No new colour literals** in components. Use the semantic Tailwind names (`bg-panel`, `text-ink`,
  `text-muted`, `border-line`, `bg-accent`); priority colours come from `priorityColor` in
  `lib/utils.ts`.
- **Text goes through `t()`.** No user-visible string literals in components.
- **Cache invalidation belongs in hooks.** Components call mutations; `hooks/useTasks.ts` and
  `hooks/useTags.ts` decide what to invalidate.
- **Touch targets ≥ 44 px, inputs 16 px**, and every fixed-to-edge element uses the safe-area
  helpers.
- Run `npm run build` (which typechecks) and `dotnet build` before proposing a change as done.

---

## 10. Known limitations and natural next steps

1. **No tests.** Highest-value additions: integration tests for `TasksController` filters against a
   throwaway Postgres, and a component test for the Kanban drop maths.
2. **Single user by construction** (see §1).
3. **No HTTPS in the compose file.** Service workers and "Add to Home Screen" need HTTPS outside
   `localhost`; put Caddy or Nginx with Let's Encrypt in front before exposing it.
4. **Throttle state is in-memory** — it resets on restart and is per-instance. Fine for one
   container; move to the database or Redis if the API is ever scaled out.
5. **Changing the PIN does not revoke issued tokens.** Add a token version claim to `UserSettings`
   and validate it if that matters.
6. **No recurring tasks, attachments, reminders or subtasks.** The schema has room for them;
   reminders would need a background service and Web Push (iOS supports it only for installed PWAs).
7. **`sortOrder` compaction** is not implemented (see §6) — harmless at personal scale.
