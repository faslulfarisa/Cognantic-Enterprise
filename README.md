# Cognantic — Mental Wellness Platform

> Science-based mental health care. matched clinicians, encrypted sessions, automated settlements.

Cognantic is a full-stack mental wellness platform that connects patients with verified clinicians through an AI-driven matching engine. It handles the complete care lifecycle — intake, matching, booking, live sessions via Zoom, and automated wallet settlements — across a React frontend and a .NET Clean Architecture backend.

\---

## Table of Contents

* [Overview](#overview)
* [Architecture](#architecture)
* [Project Structure](#project-structure)
* [Tech Stack](#tech-stack)
* [Getting Started](#getting-started)

  * [Prerequisites](#prerequisites)
  * [Backend Setup](#backend-setup)
  * [Frontend Setup](#frontend-setup)
* [Environment Variables](#environment-variables)
* [API Reference](#api-reference)
* [Domain Model](#domain-model)
* [Key Features](#key-features)
* [Background Services](#background-services)
* [Brand \& Design System](#brand--design-system)
* [Deployment](#deployment)
* [Contributing](#contributing)

\---

## Overview

|Layer|Technology|Port|
|-|-|-|
|Client|React 18 + TypeScript + Vite|`5173`|
|Server|ASP.NET Core 10 + MediatR + EF Core 10|`7208` (HTTPS)|
|Database|SQL Server (LocalDB in development)|—|
|Email|SMTP via MailKit / Gmail|—|
|Video|Zoom Meetings API|—|

\---

## Architecture

### Backend — Clean Architecture

The server is split into four projects following Clean Architecture principles, with a strict dependency direction: **API → Application → Domain**, and **Infrastructure → Application + Domain**.

```
Cognantic.Domain          Pure entities, no dependencies
Cognantic.Application     Use cases (CQRS via MediatR), interfaces
Cognantic.Infrastructure  EF Core, SMTP, external services
Cognantic.API             Controllers, background services, DI root
```

**CQRS with MediatR** — every feature is a self-contained Request/Response/Handler triple. No service classes. No repositories. Direct DbContext access via `ICognanticDbContext` interface, which keeps the Application layer testable without infrastructure coupling.

### Frontend — Component Architecture

```
src/
├── App.tsx                     View router + auth state
├── components/                 Global reusable components
│   ├── Header.tsx              Fixed nav — Network / Patient / Clinician / Admin
│   ├── AuthModal.tsx           Login · Register · Forgot Password (3-step OTP)
│   ├── LoadingSpinner.tsx
│   ├── EmptyState.tsx
│   └── Toast.tsx
├── context/
│   └── AuthContext.tsx         JWT storage, login/register/logout/forgot
├── hooks/
│   ├── useAuth.ts
│   └── useApi.ts               Generic data-fetching hook
├── lib/api/
│   └── apiClient.ts            Axios instance, JWT interceptor, envelope unwrapper
├── pages/
│   ├── HomePage.tsx            Landing — hero, stats, feature cards
│   ├── patient/
│   │   ├── PatientPage.tsx     Dashboard ↔ Finder flow switch
│   │   └── components/
│   │       ├── DashboardView.tsx     Active care card, sessions, wallet
│   │       ├── FinderFlow.tsx        5-step intake orchestrator
│   │       ├── FinderSteps.tsx       Step components 1–5 + Success
│   │       ├── WalletCard.tsx        Balance, escrow, top-up
│   │       └── Shared.tsx            Avatar, Pill, StepBar, helpers
│   ├── therapist/
│   │   ├── TherapistPage.tsx
│   │   └── components/
│   │       ├── StatsOverView.tsx
│   │       ├── ScheduleManager.tsx
│   │       ├── PatientList.tsx
│   │       └── EarningsView.tsx
│   ├── clinician/
│   │   └── components/
│   │       ├── ClinicianRegistrationForm.tsx   Self-registration → admin queue
│   │       └── ClinicianPatientRequests.tsx    Accept / decline assignments
│   └── admin/
│       ├── AdminPage.tsx
│       └── components/
│           ├── AdminStatsBar.tsx
│           ├── VettingPanel.tsx              Approve / reject clinician applications
│           ├── WithdrawalRequestsPanel.tsx   Approve / reject payout requests
│           ├── PerformanceTab.tsx
│           └── AuditLogTab.tsx
├── services/                   One file per backend controller
│   ├── AuthService.ts
│   ├── PatientService.ts
│   ├── ClinicianService.ts
│   ├── SessionService.ts
│   ├── WalletService.ts
│   └── AdminService.ts
├── types/
│   └── index.ts                All TypeScript interfaces matching backend DTOs
└── styles/
    └── global.css              Design tokens, utilities, component base styles
```

\---

## Tech Stack

### Backend

|Package|Version|Purpose|
|-|-|-|
|`ASP.NET Core`|10.0|Web framework|
|`MediatR`|14.1.0|CQRS dispatcher|
|`Entity Framework Core`|10.0.0|ORM|
|`EF Core SQL Server`|10.0.0|Database provider|
|`Microsoft.AspNetCore.Authentication.JwtBearer`|10.0.0|JWT authentication|
|`MailKit`|4.15.1|SMTP email (OTP, Zoom links)|
|`FluentValidation`|10.0.0|Request validation|
|`AutoMapper`|15.1.3|Object mapping|
|`BCrypt.Net-Next`|4.1.0|Password hashing|
|`Swashbuckle.AspNetCore`|10.1.5|Swagger / OpenAPI|

### Frontend

|Package|Version|Purpose|
|-|-|-|
|`React`|18.3.1|UI library|
|`TypeScript`|5.3.0|Type safety|
|`Vite`|8.0.0|Build tool + dev server|
|`Axios`|1.13.6|HTTP client|
|`React Router DOM`|7.13.2|Client routing|

\---

## Getting Started

### Prerequisites

* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* [Node.js 20+](https://nodejs.org/) with npm
* [SQL Server](https://www.microsoft.com/en-us/sql-server) (or LocalDB for development)
* A Gmail account with an [App Password](https://support.google.com/accounts/answer/185833) for SMTP
* (Optional) [Zoom OAuth App](https://marketplace.zoom.us/) credentials for Zoom link generation

\---

### Backend Setup

**1. Clone and navigate**

```bash
git clone https://github.com/your-org/cognantic.git
cd cognantic
```

**2. Configure connection string and secrets**

Edit `Cognantic.API/appsettings.Development.json` (create it if absent):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=Cognantic_P00_Synthetic;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"
  },
  "Jwt": {
    "Key": "",
    "Issuer": "Cognantic",
    "Audience": "CognanticUsers"
  },
  "Email": {
    "SmtpHost": "127.0.0.1",
    "SmtpPort": 2525,
    "Username": "synthetic@example.invalid",
    "Password": "",
    "EnableSsl": true,
    "FromEmail": "noreply@example.invalid",
    "FromName": "Cognantic"
  }
}
```

> ⚠️ \*\*Never commit `appsettings.json` with real credentials.\*\* Use `appsettings.Development.json` (already in `.gitignore`) or ASP.NET User Secrets.

**3. Apply database migrations**

```bash
cd Cognantic.API
dotnet ef database update
```

**4. Run the API**

```bash
dotnet run
# API available at https://localhost:7208
# Swagger UI at https://localhost:7208/swagger
```

\---

### Frontend Setup

**1. Install dependencies**

```bash
cd cognantic-frontend   # or wherever the React project lives
npm install
```

**2. Configure environment**

```bash
cp .env.example .env.local
```

Edit `.env.local`:

```env
VITE\_API\_URL=https://localhost:7208/api/v1
VITE\_ENV=development
```

**3. Start dev server**

```bash
npm run dev
# Frontend at http://localhost:5173
```

**4. Build for production**

```bash
npm run build
# Output in /dist
```

\---

## Environment Variables

### Frontend (`.env.local`)

|Variable|Required|Description|
|-|-|-|
|`VITE\_API\_URL`|✅|Base URL of the .NET API, e.g. `https://localhost:7208/api/v1`|
|`VITE\_ENV`|—|`development` or `production`|

### Backend (`appsettings.json`)

|Key|Description|
|-|-|
|`ConnectionStrings:DefaultConnection`|SQL Server connection string|
|`Jwt:Key`|HMAC secret — minimum 32 characters|
|`Jwt:Issuer`|JWT issuer claim|
|`Jwt:Audience`|JWT audience claim|
|`Email:SmtpHost`|SMTP server hostname|
|`Email:SmtpPort`|SMTP port (587 for TLS)|
|`Email:Username`|SMTP account email|
|`Email:Password`|SMTP app password|
|`Email:FromEmail`|Sender address shown to recipients|

\---

## API Reference

All endpoints are prefixed with `/api/v1`. Every response is wrapped in:

```json
{
  "isSuccess": true,
  "data": { ... },
  "message": "",
  "error": ""
}
```

The frontend `apiClient.ts` interceptor automatically unwraps `.data` on success, so service files receive `T` directly.

### Auth — `/api/v1/Auth`

|Method|Endpoint|Description|
|-|-|-|
|`POST`|`/login`|Email + password → JWT token|
|`POST`|`/register`|Create patient or clinician account|
|`POST`|`/forgot-password`|Send OTP to email|
|`POST`|`/reset-password`|Verify OTP and set new password|

### Patient — `/api/v1/Patient`

|Method|Endpoint|Description|
|-|-|-|
|`GET`|`/dashboard/{userId}`|Full dashboard: clinician, sessions, matches|
|`POST`|`/intake`|Save narrative, language, location, session mode|

### Match — `/api/v1/Match`

|Method|Endpoint|Description|
|-|-|-|
|`POST`|`/find`|AI match — returns ranked clinician list (score 0.0–1.0)|

### Clinician — `/api/v1/Clinician`

|Method|Endpoint|Description|
|-|-|-|
|`GET`|`/{id}/slots?date=`|Available time slots for a date|
|`GET`|`/planner/{id}`|Today's schedule + pending requests|
|`POST`|`/register`|Self-registration → admin approval queue|
|`GET`|`/{id}/patient-requests`|Patient assignments awaiting response|
|`POST`|`/request-action`|Accept or decline a patient assignment|

### Sessions — `/api/v1/Sessions`

|Method|Endpoint|Description|
|-|-|-|
|`POST`|`/book`|Book session, hold escrow, auto-create Zoom link|
|`GET`|`/upcoming/{patientId}`|Upcoming sessions with Zoom links|
|`POST`|`/end`|End session, calculate overtime charges|
|`GET`|`/earnings/{clinicianId}`|Earnings summary and transaction history|

### Wallet — `/api/v1/Wallet`

|Method|Endpoint|Description|
|-|-|-|
|`GET`|`/balance/{userId}`|Balance, escrow, available, recent transactions|
|`POST`|`/topup`|Add funds (patient wallet)|
|`POST`|`/withdraw`|Request withdrawal (clinician wallet)|

### Admin — `/api/v1/Admin`

|Method|Endpoint|Description|
|-|-|-|
|`GET`|`/stats`|Platform-wide KPIs|
|`GET`|`/vetting-list?pendingOnly=`|Clinician application queue|
|`POST`|`/vetting-action`|Approve or reject clinician onboarding|
|`GET`|`/withdrawal-requests?pendingOnly=`|Clinician payout requests|
|`POST`|`/withdrawal-action`|Approve or reject a withdrawal|

\---

## Domain Model

```
User
 ├── Patient          (UserId FK)  narrative, MRNo, resilienceScore, intake fields
 ├── Clinician        (UserId FK)  specialty, credential, hourlyRate, vettingStatus
 └── Wallet           (UserId FK)  balance, escrowBalance, ownerType

Match                 PatientId + ClinicianId + matchScore (0.0–1.0) + status

Session               PatientId + ClinicianId + sessionDate + meetLink + status
                      Tracks: amount, overtime, confirmationCode, actualStart/End

WalletTransaction     WalletId + direction (Credit/Debit) + balanceAfter + status

WithdrawalRequest     ClinicianId + amount + payoutMethod + status (Pending/Transferred/Rejected)
```

**Wallet flow:**

1. Patient tops up → `Balance += amount`, `Credit` transaction recorded
2. Session booked → `EscrowBalance += sessionFee`, funds ring-fenced
3. Session completed → clinician wallet credited, escrow released
4. Clinician requests withdrawal → `EscrowBalance += amount`, `Pending` withdrawal created
5. Admin approves → `Balance -= amount`, escrow released, `Transferred`
6. Admin rejects → escrow restored to available balance

\---

## Key Features

### Patient Journey

1. **Register / Login** — JWT-secured, role-based (`patient` | `therapist`)
2. **Intake (Step 1)** — Age group, language, location, session mode preferences
3. **Narrative (Step 2)** — Free-text concern description, up to 500 characters
4. **AI Matching (Step 3)** — Ranked clinician cards with `View Profile` drawer and `Book Now`
5. **Slot Picker (Step 4)** — Date picker + real available slots from backend
6. **Payment (Step 5)** — UPI / Card / Net Banking / Wallet, 256-bit SSL notice
7. **Confirmation** — Booking confirmed, Zoom link displayed

### Clinician Journey

* **Self-Registration** — Submit credentials → admin approval queue (VettingStatus: Pending)
* **Planner** — Today's sessions, pending match requests, schedule management
* **Patient Requests** — Accept or decline assigned patients; declined cases return to admin
* **Earnings** — Wallet balance, transaction history, withdrawal requests

### Admin Journey

* **Vetting Pipeline** — Review credentials, approve or reject clinician onboarding
* **Withdrawal Management** — Approve or reject payout requests with optional notes; wallet updated atomically
* **Platform Stats** — Total patients, clinicians, sessions, revenue, average match score
* **Performance Tab** — Top clinician leaderboard, session volume chart
* **Audit Log** — Immutable record of platform-level events

### Zoom Integration

* Zoom meeting created automatically on session booking via Zoom OAuth
* `MeetLinkDispatcher` background service polls every 60 seconds and emails Zoom links to patients and clinicians 13–17 minutes before session start
* Fallback: clients receive link immediately in the booking confirmation screen

### Security

* Passwords hashed with BCrypt
* JWT Bearer tokens, stored in `localStorage`, attached via Axios request interceptor
* 401 responses automatically clear token and user from storage
* OTP-based password reset via SMTP (3-step flow: email → OTP → new password)
* CORS locked to `localhost:5173` in development

\---

## Background Services

### `MeetLinkDispatcher`

Runs every 60 seconds. Finds sessions starting within the 13–17 minute notification window that have not yet had their Zoom link dispatched. Sends the link by email to both patient and clinician, then marks `Session.LinkSentAt` to prevent duplicate sends.

```csharp
// Notification window constants
private const int NotifyWindowMin = 13;
private const int NotifyWindowMax = 17;
```

\---

## Brand \& Design System

Typography: **Sora** (body) + **DM Serif Display** (headings and numbers)

|Token|Hex|Usage|
|-|-|-|
|`--forest`|`#39786A`|Primary CTA, active states, borders|
|`--sage`|`#9AA57B`|Accents, pills, secondary borders|
|`--sage-light`|`#D6EEF0`|Light surface tones|
|`--cream`|`#DFD8BE`|Warm card backgrounds|
|`--cream-bg`|`#F7F6F2`|Page background|
|`--charcoal`|`#1C1C1E`|Primary text, dark cards|
|`--success`|`#10B981`|Positive states|
|`--warning`|`#F59E0B`|Caution states|
|`--danger`|`#EF4444`|Error and destructive states|
|`--purple`|`#8B5CF6`|Admin accents|

All tokens live in `src/styles/global.css` under `:root`. Components consume them via CSS variables — never hardcoded hex values.

\---

## Deployment

### Backend

```bash
dotnet publish -c Release -o ./publish
# Host on Azure App Service, AWS Elastic Beanstalk, or any IIS/Kestrel server
# Set production connection string via environment variable or Key Vault
```

For production, update `appsettings.json`:

* Replace `TrustServerCertificate=True` with a properly signed certificate
* Rotate the `Jwt:Key` to a cryptographically random 64-character string
* Store all secrets in Azure Key Vault or AWS Secrets Manager — never in source control

### Frontend

```bash
npm run build
# Upload /dist to any static host: Vercel, Netlify, Azure Static Web Apps, S3 + CloudFront
```

Update `VITE\_API\_URL` to your production API URL and configure CORS in `Program.cs` to allow your production domain.

### CORS

```csharp
// Program.cs — add production origin
policy.WithOrigins(
    "http://localhost:5173",
    "https://your-production-domain.com"
)
```

\---

## Contributing

1. Fork the repository
2. Create a feature branch: `git checkout -b feature/your-feature-name`
3. Follow existing patterns:

   * Backend: one CQRS feature = one folder with `Request`, `Response`, `Handler`, `Validator`
   * Frontend: one page = one folder with sub-components; no inline logic in page files
4. Run type-check before committing: `npm run typecheck`
5. Open a Pull Request with a clear description of what changed and why

\---

## License

Private — All rights reserved. Cognantic © 2026.

