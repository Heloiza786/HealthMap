# AGENTS.md — HealthMap / MedCloud

Medical appointment scheduling system with two integrated layers:

1. **Frontend SPA** — vanilla JS + HTML + CSS (`MedCloud` in `js/data.js`), persisted in `localStorage`. When the .NET API is reachable, `data.js` uses it via synchronous XHR (API-first); otherwise it falls back to the offline demo mode.
2. **Backend .NET** — ASP.NET Core Minimal API in layers (Domain / Infrastructure / Api) persisting to **SQLite via EF Core** (`AppDbContext`), with session authentication, per-profile authorization and account flows (email confirmation, password reset).

> Note: the project brands itself both "HealthMap" (UI titles) and "MedCloud" (JS namespaces, server, README). These are the same system. UI is in Portuguese (pt-BR).

## Running

No frontend build step. To view the app, serve the repo root over HTTP and open `index.html` (which redirects to `pages/LoginInicial/LoginInicial.html`).

- Frontend: open `index.html` directly, or `npx serve` / any static server from the repo root. Do NOT open individual pages via `file://` as JS uses relative paths.
- Backend API: `dotnet run --project src/HealthMap.Api` → `http://localhost:5177` (Swagger in Development). Creates/seeds `healthmap.db` automatically.
- Email backend (optional, only for SMTP/backend email mode): `cd server && npm install && npm start` (defaults to port 3000, env `BACKEND_PORT`). There is no `test` or `build` script.
- Tests: `dotnet test HealthMap.sln` and `cd tests/HealthMap.Frontend.Tests && node --test`.

## Architecture

### Frontend (all plain `<script>` tags, no modules)

1. `js/data.js` — `MedCloud` (IIFE). Data layer with `localStorage` (`medcloud_data`) as offline fallback and the .NET API as the source of truth when available (`apiRequest` via synchronous XHR; base URL `window.HEALTHMAP_API_URL` or `http://localhost:5177/api`). Handles auth, CRUD, stats, password reset, email confirmation and notification scheduling.
2. `js/app.js` — global helpers: `requireAuth(tipo)`, `toggleTheme()`, `showToast()`, `formatDate()`, `openModal()/closeModal()`, `showLoading()`, `initBottomNav()`.
3. `js/email-service.js` — `MedCloudEmail` (IIFE). Client-side email sending (emailjs, smtp-via-backend, sendgrid, mailgun, resend) configured from `localStorage`.
4. `js/notification-worker.js` — `MedCloudNotificationWorker` (IIFE). Auto-starts on page load, calls `MedCloud.processarNotificacoesPendentes()` every 60s.

### Backend .NET (SQL + security)

- `src/HealthMap.Domain` — entities, repository interfaces, services: `AuthService`/`PasswordHasher` (PBKDF2), `ConsultaService`, `FeedbackService`, `SessaoService` (session tokens), `ContaService` (registration/email confirmation/password reset), `ControleAcessoService` (RBAC rules per profile), `AuditoriaService`.
- `src/HealthMap.Infrastructure` — `AppDbContext` (EF Core/SQLite: 16 tables with keys, unique indexes, FKs) and `Ef*Repository` implementations; `EmailSenderComLog` (transactional email log).
- `src/HealthMap.Api` — Minimal API endpoints, DTOs, middleware: `ErrorHandlingMiddleware` (DomainException → 422), `AuthenticationMiddleware` (validates `Authorization: Bearer <token>` against `Sessoes`; user available via `http.GetUsuarioAutenticado()` / `http.ExigirAutenticado()`).

### Security rules (Aulas 11–14)

- All sensitive endpoints require a valid session token (401 otherwise; invalid tokens are audited).
- Médicos see/change only their own consultas; patients only their own; admin/secretária see all (mutations: médico responsável or admin).
- Patient records (`/api/pacientes/{id}` and `/{id}/historico`) require a care relationship for médicos; denied attempts return 403 and are written to `RegistrosAuditoria`.
- Registration requires `confirmarSenha`, unique/valid email and LGPD consent; creates an email-confirmation token (24 h, single use, hashed at rest). Login returns 403 `EMAIL_NAO_CONFIRMADO` until confirmed.
- Password reset: anti-enumeration, token 1 h single-use; successful reset revokes all user sessions.
- LGPD: consent fields on `Usuario`, `GET /api/lgpd/exportar`, `POST /api/lgpd/anonimizar`, audit retention (`Privacidade:RetencaoAuditoriaDias`, default 180 days), privacy notice page `pages/Privacidade` and docs in `docs/lgpd/`.

### Data model key shapes (offline `medcloud_data`)

- `administradores`, `medicos`, `pacientes` — arrays of users with `id`, `nome`, `email`, `senha` (plaintext — offline demo only), `telefone`, `foto`, optional `emailConfirmado`. Médicos add `crm`, `especialidade`; pacientes add `cpf`.
- `consultas` — `id`, `pacienteId`, `medicoId`, `data` (`YYYY-MM-DD`), `hora` (`HH:MM`), `status` (`pendente | confirmada | concluida | cancelada | reagendada`), `observacoes`, `criadaEm`.
- `currentUser`, `resetTokens`, `tokensConfirmacao`, `emailLog`, `notificationSettings`.

## Conventions & patterns

### Script/style loading order (critical)
Every page `<head>` must load CSS/JS in this relative order, otherwise globals are undefined at `DOMContentLoaded`:

```
<script src="../../js/data.js"></script>
<script src="../../js/app.js"></script>
<script src="../../js/email-service.js"></script>
<script src="../../js/notification-worker.js"></script>
```

Paths use `../../` from `pages/<Subfolder>/`. `data.js` must precede `app.js` (which calls `MedCloud`), and both precede `email-service.js`/`notification-worker.js`.

CSS order: `design-system.css` → `reset.css` → `components.css` → `animations.css` → `admin.css` → `responsive.css`, then a page-local `.css`.

### Auth guard (page init pattern)
```js
document.addEventListener('DOMContentLoaded', function () {
    const user = requireAuth('medico'); // or 'paciente' / 'admin'
    if (!user) return;
    // ... render using user.id
});
```

### One page = one folder
`pages/<PageName>/<PageName.html`> with optional `<PageName>.css`. Inline `<script>` at the bottom of the body holds page-specific logic. Navigation uses `../` or `../../` relative links.

### Consistency rules
- Always use the shared `MedCloud` API rather than touching `localStorage` directly — `data.js` owns all reads/writes.
- In `MedCloud`, account/consult flows are **API-first with local fallback**: if the API answers with an error, the error is authoritative (no fallback, to avoid bypassing e-mail confirmation); fallback happens only on network failure (`response.networkError`).
- Backend: keep authorization checks in the endpoints/services (not only in the UI); audit denied attempts via `AuditoriaService`.
- UI copy and messages are Portuguese.
- Use CSS custom properties from `design-system.css` — do not hardcode hex colors.
- Reuse existing helpers: `formatDate`, `getStatusLabel`, `getStatusBadgeClass`, `showToast`, `openModal`.
- New notification types/messages: return consistently shaped objects `{ success: true/false, error/message }`.
- Minimum password length: 8 (both backend `ContaOpcoes` and frontend validation).

## Gotchas

- **No modules**: declarations are global. Keep the namespaces (`MedCloud`, `MedCloudEmail`, `MedCloudNotificationWorker`) intact; do not convert to ESM.
- **API base URL** is fixed at load time from `window.HEALTHMAP_API_URL` or defaults to `http://localhost:5177/api`. In Node tests, `XMLHttpRequest` is undefined → `apiRequest` returns `networkError` and the offline fallback is exercised (tests inject a mock XHR for API-mode tests).
- **Plaintext passwords in the offline SPA** (`senha`) are intentional demo behavior; the .NET backend always stores PBKDF2 hashes and never accepts plaintext comparison for new accounts.
- **Demo logins**: backend seeds `admin@healthmap.com`/`admin123`, `medico@gmail.com`/`123`, `paciente@gmail.com`/`123`, plus `ana.costa@healthmap.com`/`123`, `joao.santos@healthmap.com`/`123`, `secretaria@gmail.com`/`123` (all with confirmed email). The SPA offline seed keeps `admin@medcloud.com`/`admin123`.
- **Email config lives in `localStorage`** for the SPA (`EMAILJS_*`, `SMTP_*`, `EMAIL_PROVIDER`, etc.). The .NET API uses `Email:DevMode` to return `_devToken` in confirmation/reset responses instead of real SMTP.
- **Password reset / email confirmation** always return generic messages (anti-enumeration) and include `_devToken` only in DevMode/offline mode.
- **Conflict checking** in `criarConsulta`/`reagendarConsulta` is on `(medicoId, data, hora)` ignoring cancelled appts; hour is compared as string, date as `YYYY-MM-DD`. The API `ConsultaService` checks a 30-minute window and doctor availability.
- **`notification-worker.js`** runs a `setInterval` forever on every page load and logs to console — spammy but intentional.
- **`index.html`** is just a meta-refresh to the login page.
- **Legacy JSON repositories** (`JsonDatabase`, `*Repository` without the `Ef` prefix) remain in the codebase for reference but are not registered in `Program.cs`.
- **Test database**: integration tests set `ConnectionStrings__HealthMap` and `Email__DevMode=true` env vars (see `TestApiFactory`); xUnit runs without parallelization across collections.
- **Old plan docs** (`plans/audit-and-improvement-plan.md`) reference stale paths — historical, not authoritative. Current schedule/status: `plans/cronograma.md`.
