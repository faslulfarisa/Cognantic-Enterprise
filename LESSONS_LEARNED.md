# Lessons Learned — Cognantic

> A candid record of technical decisions, hard-won insights, dead ends, and patterns that worked well during the development of the Cognantic mental wellness platform. Intended for contributors, future maintainers, and anyone building a similar full-stack health-tech product.

---

## Table of Contents

1. [Architecture Decisions](#1-architecture-decisions)
2. [Backend — .NET / CQRS](#2-backend--net--cqrs)
3. [Frontend — React / TypeScript](#3-frontend--react--typescript)
4. [Authentication & Security](#4-authentication--security)
5. [Database & EF Core](#5-database--ef-core)
6. [Wallet & Financial Logic](#6-wallet--financial-logic)
7. [Zoom Integration](#7-zoom-integration)
8. [Email & SMTP](#8-email--smtp)
9. [Component Architecture](#9-component-architecture)
10. [State Management](#10-state-management)
11. [API Contract Design](#11-api-contract-design)
12. [What We Would Do Differently](#12-what-we-would-do-differently)
13. [Patterns That Proved Their Worth](#13-patterns-that-proved-their-worth)

---

## 1. Architecture Decisions

### Clean Architecture was the right call — but naming discipline matters

Separating Domain, Application, Infrastructure, and API into four distinct projects forced clear thinking about where each piece of logic belonged. The payoff was real: swapping the email provider required changes only in `Cognantic.Infrastructure`, touching no business logic.

**The trap we fell into:** the Infrastructure project has a persistent typo in its folder name (`Cognantic.Infrastucture`) that propagated into namespaces and project references. It was caught late and required careful namespace aliasing to avoid breaking compiled output. **Lesson: spell-check project names before the first commit. Renaming a .NET project mid-development is painful.**

### Don't share DTOs between layers

Early versions passed EF Core entities directly out of controllers. This coupled the API contract to the database schema — any column rename broke the frontend immediately. The fix was adding dedicated Response DTOs in the Application layer and mapping explicitly.

**Rule we adopted:** Domain entities never leave the Application layer. Controllers return only Response DTOs.

### CQRS without over-engineering

Using MediatR for CQRS gave us a clean pattern: every feature is a self-contained `Request / Handler / Response` triple. We deliberately skipped the repository pattern because EF Core's `DbContext` already acts as a Unit of Work. Adding a repository on top would have been abstraction for its own sake.

**What this bought us:** Feature folders are genuinely self-contained. A new developer can open `Features/Wallet/Withdraw/Wallet_Withdraw.cs` and understand the entire withdrawal feature in one file.

---

## 2. Backend — .NET / CQRS

### MediatR version mismatch caused silent failures

`Cognantic.API` referenced MediatR 14.x while `Cognantic.Application` referenced MediatR 10.x. Both compiled without error. At runtime, handlers registered from Application were not discovered by the mediator in API. The fix was aligning both projects to the same major version.

**Lesson:** Always pin MediatR to the same version across every project in a solution. Add a `<PackageReference>` to the solution-level `Directory.Packages.props` when possible.

### Handler resolution depends on the correct assembly scan

```csharp
// WRONG — scans the wrong assembly
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));

// CORRECT — must point at the Application assembly
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(
        typeof(Cognantic.Application.Features.Auth.LoginHandler).Assembly));
```

Getting this wrong means handlers silently do nothing. Always verify by hitting Swagger immediately after adding a new handler.

### ICognanticDbContext interface saved us during testing

Defining `ICognanticDbContext` and programming handlers against the interface rather than the concrete `CognanticDbContext` meant we could swap in an in-memory implementation for unit tests without touching any handler code. This was especially valuable for wallet and withdrawal logic where we needed deterministic test scenarios.

### FluentValidation validators must be registered explicitly

FluentValidation does not auto-discover validators unless you call `AddValidatorsFromAssembly`. We had validators defined but not wired, so invalid requests reached handlers and caused obscure null-reference exceptions rather than clean 400 responses. Fixed by adding assembly scanning in `Program.cs`.

### camelCase JSON serialization must be set globally

The frontend expects camelCase (`clinicianId`, `matchScore`). .NET defaults to PascalCase. Setting `JsonNamingPolicy.CamelCase` globally in `AddControllers().AddJsonOptions(...)` is the right approach. Avoid `[JsonPropertyName]` attributes on individual properties — they scatter config and become inconsistent.

---

## 3. Frontend — React / TypeScript

### One service file per controller, one type file for everything

Having a separate service file per backend controller (`AdminService.ts`, `WalletService.ts`, etc.) made it easy to find and update API call sites. Keeping all TypeScript interfaces in a single `types/index.ts` file — rather than co-locating them with components — made it trivial to keep DTOs in sync with the backend.

**Anti-pattern we avoided:** Defining interfaces inline inside component files. This creates drift where two components have subtly different definitions of the same DTO.

### Axios interceptor for envelope unwrapping

Every API response is wrapped in `{ isSuccess, data, error, message }`. Rather than unwrapping this envelope in every service method, the response interceptor handles it once:

```typescript
// All services receive T directly, not Result<T>
const interceptor = (res: AxiosResponse<ApiResult>) => {
  if (envelope.isSuccess === false) return Promise.reject(new Error(envelope.error))
  return envelope?.data ?? envelope
}
```

This was the single most impactful frontend decision. Service files are clean, call sites are readable, and error handling is consistent everywhere.

### Never trust `localStorage` for role-gating

Early builds read `localStorage.getItem('role')` to determine which dashboard to show. A patient could manually change their role in DevTools and access the clinician planner. The fix was to always derive role from the decoded JWT or from the `AuthContext` user object — which was set by the server's login response — not from client-writable storage.

### Type `ViewType` prevented a whole class of routing bugs

Using a discriminated union `type ViewType = 'home' | 'patient' | 'therapist' | 'admin'` and switching on it in `App.tsx` meant TypeScript caught every invalid view transition at compile time. No runtime 404s, no blank screens from mistyped strings.

---

## 4. Authentication & Security

### JWT key length matters at runtime, not at compile time

A JWT key shorter than 256 bits (32 characters) causes `System.ArgumentOutOfRangeException` at startup under certain algorithm configurations — not a compiler warning, not a type error. This surfaced only in staging when we moved to a shorter test key.

**Lesson:** Validate `Jwt:Key` length at startup:
```csharp
var key = builder.Configuration["Jwt:Key"]!;
if (key.Length < 32) throw new InvalidOperationException("JWT key too short.");
```

### Password reset OTP must expire server-side

The forgot-password flow stores a reset token and expiry in `User.ResetToken` and `User.ResetTokenExpiry`. Forgetting to check `ResetTokenExpiry` in the reset handler meant tokens were valid forever. This was caught in internal review before going live, but it was a near miss.

**Checklist for any OTP/token flow:**
- [ ] Token is hashed before storage (not plaintext)
- [ ] Expiry is checked on use
- [ ] Token is single-use (cleared after successful reset)
- [ ] Brute-force protection (rate limiting or attempt counting)

We implemented the first two. Rate limiting remains a to-do.

### CORS must be explicit — `AllowAnyOrigin` is not acceptable in production

Development used `WithOrigins("http://localhost:5173")`. This is fine. The lesson is to never use `.AllowAnyOrigin()` as a shortcut, even temporarily — it tends to stay in the codebase.

---

## 5. Database & EF Core

### Migrations must be run from the API project, not Application

`dotnet ef` needs the startup project to resolve `DbContext` options (the connection string lives in `appsettings.json` which is in the API project).

```bash
# Always run from the API project directory
cd Cognantic.API
dotnet ef migrations add YourMigrationName
dotnet ef database update
```

Running from the wrong directory gives a cryptic error about unable to find `DbContextOptions`.

### `RowVersion` concurrency tokens on financial entities

`Wallet` and `WithdrawalRequest` carry a `byte[]? RowVersion` concurrency token. This prevents two concurrent requests from updating the same wallet row and producing an incorrect balance. EF Core maps this to a `rowversion` / `timestamp` column automatically.

**Do not skip concurrency tokens on any entity that holds money.** A race condition on wallet balance is a financial integrity issue, not just a bug.

### Owned entities vs separate tables

We stored `WalletTransaction` as a separate table rather than an owned entity. This was the right call — transaction history needs independent querying, sorting, and pagination that owned collections in EF Core handle poorly.

### Snapshot migrations vs explicit Designer files

EF Core generates both a migration file and a `*.Designer.cs` snapshot file. Do not hand-edit the snapshot — it is regenerated on every `migrations add`. Only edit the up/down migration itself when adjustments are needed.

---

## 6. Wallet & Financial Logic

### Escrow is not the same as balance

The most important invariant in the wallet system:

```
Available = Balance - EscrowBalance
```

`Balance` is the total deposited. `EscrowBalance` is the ring-fenced portion held for pending sessions or pending withdrawals. `Available` is what can be spent or withdrawn today.

Violating this invariant — for example, deducting from `Balance` without adjusting `EscrowBalance` when a withdrawal is approved — produces a permanently incorrect escrow figure. Every wallet mutation must reason about all three fields simultaneously.

### Withdrawal approval must be atomic

The withdrawal approval handler must update `WithdrawalRequest.Status`, deduct `Wallet.Balance`, release `Wallet.EscrowBalance`, and insert a `WalletTransaction` record — all in a single `SaveChangesAsync` call. If any step is split into a separate save, a crash between saves leaves the system in an inconsistent state.

### Test the rejection path as carefully as the approval path

The rejection path is less exciting to test but more financially dangerous. A rejected withdrawal must restore `EscrowBalance` (funds become available again) without touching `Balance`. Missing this means patients are permanently unable to withdraw funds they actually own.

---

## 7. Zoom Integration

### Zoom OAuth tokens expire — plan for token refresh

The Zoom OAuth access token has a short TTL (typically 1 hour). Our `ZoomService` does not currently handle token refresh automatically. In production usage beyond one hour, Zoom API calls begin returning `401 Unauthorized` silently. The fix is to implement OAuth token refresh using the refresh token, or switch to Zoom Server-to-Server OAuth which does not have this issue.

### Zoom meeting creation is a network call — it can fail

The session booking endpoint calls Zoom's API synchronously. If Zoom is unreachable, the booking fails even if everything on our side is correct. The booking handler wraps the Zoom call in a try/catch and proceeds without a meet link if Zoom fails — the `MeetLinkDispatcher` background service then retries link generation before the session.

**Pattern:** Never make a third-party API call a hard dependency of a booking confirmation. Degrade gracefully and retry asynchronously.

### The 15-minute notification window is a product decision baked into code

`MeetLinkDispatcher` uses `NotifyWindowMin = 13` and `NotifyWindowMax = 17` (13–17 minutes before session start). This is a product decision that should live in configuration, not as hardcoded constants. Move these to `appsettings.json` to allow adjustment without redeployment.

---

## 8. Email & SMTP

### Gmail App Passwords are not the account password

Using a Gmail App Password (a 16-character code generated in Google Account settings) is required when two-factor authentication is enabled. Using the actual Gmail password fails immediately with an authentication error. This confused early setup.

**Commit the SMTP configuration structure to the repo, but never the credentials.** The `appsettings.json` in the repository should show the shape of the configuration with placeholder values.

### MailKit, not SmtpClient

`System.Net.Mail.SmtpClient` is obsolete and does not support modern TLS configurations reliably. MailKit is the correct choice for .NET SMTP. Our `SmtpEmailService` uses MailKit's `MailMessage` and `SmtpClient`.

### Email delivery is not guaranteed

We send Zoom links by email 15 minutes before sessions. Email can end up in spam, be delayed by the provider, or fail silently. The fallback — displaying the Zoom link directly in the patient dashboard and booking confirmation screen — is essential. Email notifications are a convenience, not the primary delivery channel.

---

## 9. Component Architecture

### Pages should orchestrate, not implement

The best pattern we found: page files (`PatientPage.tsx`, `AdminPage.tsx`) manage top-level state and data fetching. They pass data down to focused sub-components that contain only UI logic. This keeps page files readable at a glance and sub-components independently testable.

**Sign that a page component is too large:** you have to scroll more than one screen to understand its full structure. Extract a component.

### The FinderFlow / FinderSteps split

The 5-step intake flow was originally one 600-line component. Splitting it into:
- `FinderFlow.tsx` — state machine, API calls, step transitions
- `FinderSteps.tsx` — one exported component per step, purely presentational

...made each step trivial to reason about. The step components are stateless except for local UI state (e.g., which payment method is selected). All data flows through props.

### ProfileDrawer must be a drawer, not a modal

The original clinician match screen opened a centre modal for "View Profile". The correct pattern — copied from the original frontend — is a right-side sliding drawer (`animate-slide-right`, `justifyContent: 'flex-end'`). The drawer feels natural for a profile detail view because it preserves the card list context behind it. Modals interrupt; drawers extend.

### Avoid hardcoded colours in component `style` props

Every `style={{ color: '#39786A' }}` in a component is a maintenance liability. The design token `var(--forest)` conveys intent. The hex value does not. We had to do a pass to replace dozens of hardcoded values after a brand accent adjustment.

---

## 10. State Management

### Context API was sufficient — we did not need Redux

The only global state is the authenticated user and JWT token, managed in `AuthContext`. Everything else — dashboard data, match results, slot selections — is local component state passed via props or fetched fresh on mount.

**When Redux is not needed:** when global state is small, changes are infrequent, and most data is server-owned. Over-reaching for Redux adds boilerplate that becomes a maintenance burden.

### `localStorage` for persistence, context for reactivity

The auth pattern: persist `cognantic_token` and `cognantic_user` to `localStorage` so they survive page refresh. Read them back into `AuthContext` on startup. All components read from context, never directly from `localStorage`. This means a single `logout()` call clears both the in-memory state and the persisted state atomically.

### `refreshKey` is a simple and effective cache-buster

After a booking is confirmed, the patient dashboard needs to reflect the new session. Rather than a global cache invalidation system, `PatientPage` increments a `refreshKey` integer, which `DashboardView` receives as a `useEffect` dependency. When it changes, the dashboard re-fetches. Simple, explicit, zero magic.

---

## 11. API Contract Design

### Score is 0.0–1.0, display is multiplied by 100

The backend returns `matchScore` as a `double` between 0 and 1 (e.g., `0.6`). The frontend displays it as a percentage (`60%`). This conversion must happen in exactly one place — the component that renders it — not scattered across service files or type definitions.

```typescript
const scorePct = Math.round(match.score * 100)  // only place this calculation lives
```

Letting this conversion drift into multiple places causes display inconsistencies.

### ISO 8601 dates everywhere, timezone handling on the client

All date/times are stored and transmitted as UTC ISO 8601 strings. The frontend converts to local time for display using `toLocaleTimeString` and `toLocaleDateString`. Never store timezone-adjusted dates in the database — it makes server-side date arithmetic unreliable.

The one exception that caused a bug: the backend returned slot times without a `Z` suffix (`2026-03-26T09:00:00`), which browsers interpret as local time on some platforms and UTC on others. The fix was appending `Z` during normalisation in the frontend before passing to `new Date()`.

### `pendingOnly` query parameters default to `true`

Admin list endpoints (`/vetting-list`, `/withdrawal-requests`) accept `pendingOnly=true/false`. Defaulting to `true` means the common case (showing only pending items) requires no parameter, and showing all historical records is an explicit opt-in. This kept admin panels fast and uncluttered by default.

---

## 12. What We Would Do Differently

**Rate limiting on auth endpoints.** `POST /auth/login` and `POST /auth/forgot-password` have no rate limiting. This is a security gap. ASP.NET Core's `Microsoft.AspNetCore.RateLimiting` middleware should be added before production launch.

**Structured logging from day one.** `Console.WriteLine` and `_logger.LogError(ex, "message")` are scattered inconsistently. A structured logging provider (Serilog with Seq or Application Insights) from the start would have made debugging production issues far faster.

**Feature flags for new admin features.** The withdrawal approval panel and clinician registration flow were developed in parallel with the existing vetting pipeline. Feature flags would have allowed safer incremental rollout rather than deploying everything at once.

**Separate the Clinician registration concept from the User registration.** Currently, a clinician registers as a `User` (role = "therapist") and then submits a separate `Clinician` profile. This two-step flow is confusing in the UI. Ideally, a single registration flow would create both records atomically.

**TypeScript strict mode from the start.** `strict: true` in `tsconfig.json` was not enabled from day one. Enabling it later surfaced dozens of implicit `any` types and missing null checks that had to be resolved before the type-check step could pass. Starting strict is dramatically easier than retrofitting it.

**Do not put credentials in `appsettings.json` — ever.** Even for development. Use `dotnet user-secrets` from day one. It takes two minutes to configure and prevents the inevitable accidental commit of a real password.

---

## 13. Patterns That Proved Their Worth

**`Result<T>` return type on all handlers.** Every handler returns `Result<T>` with `IsSuccess`, `Data`, `Error`, and `Message`. Controllers always check `IsSuccess` before calling `Ok()` vs `BadRequest()`. This pattern eliminated an entire category of unhandled exceptions reaching the client as 500 errors.

**Component naming convention: suffix by role.** `VettingPanel`, `WithdrawalRequestsPanel`, `ClinicianPatientRequests` — the suffix describes what the component does, not what it contains. This made the component tree self-documenting.

**`onError` on `<img>` tags.** Every avatar `<img>` has `onError` that hides the broken image, revealing the initials fallback behind it. Without this, broken avatar URLs show browser-default broken image icons inside styled components — it looks terrible.

**`window.scrollTo({ top: 0, behavior: 'smooth' })` on step transitions.** A multi-step flow where the viewport stays at the bottom of the previous step is disorienting. Scrolling to top on every step change costs one line and makes the flow feel polished.

**`flexShrink: 0` on avatars.** Every avatar in a flex row needs `flexShrink: 0`. Without it, long clinician names cause the avatar to compress on narrow screens. This was fixed in four places after we noticed it in browser DevTools.

**Empty state components as first-class citizens.** `EmptyState` with an icon, title, and subtitle is used everywhere a list might be empty — patient requests, vetting queue, withdrawal requests. An empty screen without explanation erodes trust. Handle the empty state before writing the loaded state.

---

*Document maintained by the Cognantic engineering team. Update this file after every significant architectural decision, incident, or refactor.*
