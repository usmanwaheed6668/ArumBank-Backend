# ARUM Bank — Digital Banking Web API (.NET 10)

Enterprise-ready, Clean Architecture **ASP.NET Core Web API (.NET 10 / C# 14)** backend for **ARUM Bank**, integrating with an existing **Microsoft SQL Server** database (`BankingSystem`), **Redis**, **Supabase Storage** (private bucket `banking-docs`), **MailKit (SMTP)**, and **QuestPDF**.

---

## 1. Key Capabilities

- **1,000 Pre-Seeded Demo Customers** across 4 account types (`Asaan Digital`, `Current`, `Saving`, `Freelancer Digital`) with BCrypt-hashed credentials (`$2b$10$...`) and full transaction, card, cheque, loan, bill, and notification history.
- **Real User Sign-Up & Hybrid OTP Verification:**
  - `multipart/form-data` registration with account-type-specific validation and KYC document uploads to Supabase private bucket `banking-docs`.
  - **60-second Email OTP** stored as SHA-256 hash in **Redis** (TTL + max 3 attempts + 30s resend cooldown) with a permanent audit trail in SQL Server `dbo.VerificationCode`.
- **Hybrid Data Access (Database-First):**
  - **Dapper** for high-throughput calls to SQL Server stored procedures (`usp_*`), views (`vw_*`), and table-valued functions (`fn_*`).
  - **Entity Framework Core** for LINQ pagination/filtering/sorting, CRUD, and optimistic concurrency (`RowVer`).
- **On-Demand Branded PDFs (QuestPDF):**
  - Dynamic **E-Receipts** (`/api/v1/receipts/{id}/pdf`) and **E-Statements** (`/api/v1/reports/statement/pdf`) streamed as `application/pdf`.

---

## 2. Solution Architecture

```text
ArumBank.slnx
├── src/
│   ├── ArumBank.Domain/           # Encapsulated entities, enums, domain exceptions, abstractions & interfaces
│   ├── ArumBank.Application/      # DTOs, FluentValidation rules, XSS sanitizer, strategy/service contracts, IOptions
│   ├── ArumBank.Infrastructure/   # EF Core BankingDbContext, Dapper factory, Redis cache, Supabase, MailKit, QuestPDF
│   └── ArumBank.API/              # Controllers, RBAC/ABAC policies, middlewares, rate limiting, health checks, Swagger
└── sql/
    ├── Database.sql               # Full schema, lookups, views, triggers, stored procedures, and seed procedures
    ├── update_user_passwords.sql  # BCrypt password hashes for the 1,000 seeded users
    └── 07_backend_additions.sql   # Incremental patch: StudentDeclaration constraint + dbo.RefreshToken
```

### OOP & Design Patterns
- **Encapsulation:** Domain entities use private setters, invariant-enforcing constructors, and domain methods (`Account.Activate()`, `Customer.UpdateContact()`, `RefreshToken.Revoke()`).
- **Strategy + Factory Pattern:**
  - `IAccountOnboardingStrategy` (`AsaanOnboardingStrategy`, `CurrentOnboardingStrategy`, `SavingOnboardingStrategy`, `FreelancerOnboardingStrategy`) resolved via `IAccountOnboardingStrategyFactory`.
  - `IDashboardProfileProvider` (`AsaanProfileProvider`, `CurrentProfileProvider`, `SavingProfileProvider`, `FreelancerProfileProvider`) resolved via `IDashboardProfileProviderFactory`.
- **Composition over Inheritance:** Fine-grained interfaces (`IAuditable`, `IConcurrencyAware`) avoid multiple-inheritance diamond ambiguity.

---

## 3. Prerequisites & Local Setup

### A. Software
- [.NET 10 SDK](https://dotnet.microsoft.com/)
- **Microsoft SQL Server** (Local/Express/Developer)
- **Redis** running on `localhost:6379` (e.g., `Redis.Redis` on Windows or Docker `redis`)

### B. Database Setup
Run the scripts in `sql/` in order using **SSMS** (see [sql/README.md](sql/README.md)):
1. `sql/Database.sql`
2. `sql/update_user_passwords.sql`
3. `sql/07_backend_additions.sql`

### C. Secrets & Configuration (Never Hardcoded)
Configure sensitive settings using **.NET User Secrets**:

```powershell
cd src/ArumBank.API
dotnet user-secrets init

# Required: 32+ character signing key for JWT
dotnet user-secrets set "Jwt:SigningKey" "YOUR-STRONG-32+-CHAR-SIGNING-KEY"

# Required for KYC uploads & signed URLs (Supabase private bucket: banking-docs)
dotnet user-secrets set "Supabase:ProjectUrl" "https://YOUR-PROJECT-REF.supabase.co"
dotnet user-secrets set "Supabase:ServiceRoleKey" "YOUR-SUPABASE-SERVICE-ROLE-KEY"

# Optional in Development (when omitted, OTP is logged to console/Serilog)
dotnet user-secrets set "Email:Host" "smtp.example.com"
dotnet user-secrets set "Email:Username" "smtp-user"
dotnet user-secrets set "Email:Password" "smtp-pass"
```

Verify stored secret keys (without printing values):
```powershell
dotnet user-secrets list
```

---

## 4. Running & Verifying

```powershell
cd src/ArumBank.API
dotnet run
```

- **Swagger UI:** `http://localhost:5159/swagger`
- **Liveness Probe:** `http://localhost:5159/health/live` (`200 Healthy`)
- **Readiness Probe (SQL Server + Redis):** `http://localhost:5159/health/ready` (`200 Healthy`)

---

## 5. Security & Enterprise Controls

| Feature | Implementation |
|---|---|
| **Authentication** | Short-lived JWT Bearer (15 min) + Refresh Token Rotation (SHA-256 stored in `dbo.RefreshToken`). |
| **Token Theft Detection** | Reusing a revoked refresh token revokes the entire token family (`FamilyId`). |
| **Logout Blacklist** | Active JWT `jti` is blacklisted in Redis until expiry (`JwtBearerEvents.OnTokenValidated`). |
| **Account Lockout** | `dbo.LoginHistory` inserts trigger automatic 30-min lockout after 5 failed attempts. |
| **RBAC Policies** | `CanRequestLoan`, `CanRequestChequeBook` (block `Asaan Digital`), plus per-account-type policies. |
| **ABAC Ownership** | Strict ownership checks ensure users can only access their own accounts, documents, receipts, loans, cards, and notifications (`403 Forbidden` otherwise). |
| **Rate Limiting** | `AuthPolicy` (5 req/min per IP), `TransactionPolicy` (20 req/min sliding per user), `GeneralPolicy` (100 req/min per user), returning `429` + `Retry-After`. |
| **Idempotency** | Money-moving POSTs require a GUID `Idempotency-Key` header enforced by `dbo.usp_PostTransaction`. |
| **Optimistic Concurrency** | `Account.RowVer` (`ROWVERSION`) checked on profile contact updates (`409 Conflict` on mismatch). |
| **Hardening** | 100% parameterized SQL, FluentValidation + `InputSanitizer` (XSS stripping), CORS allowlist, `ForwardedHeaders`, Security Headers (`X-Frame-Options: DENY`, `nosniff`, `CSP`), RFC 7807 `ProblemDetails`, Serilog + `X-Correlation-ID`. |

---

## 6. API Endpoints Overview

### Auth (`/api/v1/auth`)
- `POST /signup` (`multipart/form-data`) — Create pending customer/account, upload KYC to Supabase, send 60s Email OTP
- `POST /verify-otp` — Verify 6-digit OTP, activate account, post initial deposit, issue JWT + Refresh Token
- `POST /resend-otp` — Resend OTP (30s Redis cooldown)
- `POST /login` — Authenticate with username + BCrypt password
- `POST /refresh` — Rotate refresh token
- `POST /logout` — Revoke refresh token & blacklist active JWT `jti`

### Lookups (`/api/v1/lookups`) — Redis Cached + `ETag` (`304 Not Modified`)
- `GET /all`
- `GET /account-types`, `/provinces`, `/cities/{provinceId}`, `/occupations`, `/income-sources`, `/business-categories`, `/account-purposes`, `/freelance-platforms`, `/telecom-operators`, `/card-types`, `/billers`, `/loan-types`, `/charities`, `/mutual-funds`

### Dashboard, Profile & KYC Documents
- `GET /api/v1/dashboard`
- `GET /api/v1/profile`, `PUT /api/v1/profile/contact`
- `GET /api/v1/documents`, `GET /api/v1/documents/{documentId}/signed-url`, `POST /api/v1/documents/upload`

### Transactions & Payments (`Idempotency-Key` required on mutations)
- `GET /api/v1/transactions` (pagination, filtering, sorting)
- `POST /api/v1/transactions/transfer`, `POST /deposit`, `POST /withdraw`
- `GET /api/v1/bills/unpaid`, `POST /api/v1/bills/pay`
- `GET /api/v1/topups`, `POST /api/v1/topups`
- `GET /api/v1/donations`, `POST /api/v1/donations`
- `GET /api/v1/investments`, `POST /api/v1/investments`

### Loans, Cards, Cheques, Beneficiaries, Notifications
- `GET /api/v1/loans`, `GET /api/v1/loans/{loanId}/schedule`, `POST /apply`, `POST /{applicationId}/disburse`, `POST /installments/{installmentId}/pay`
- `GET /api/v1/cards`, `POST /api/v1/cards/request`, `PATCH /api/v1/cards/{cardId}/status`
- `GET /api/v1/chequebooks`, `POST /api/v1/chequebooks/request`, `POST /api/v1/cheques/{chequeId}/clear`
- `GET /api/v1/beneficiaries`, `POST /api/v1/beneficiaries`, `DELETE /api/v1/beneficiaries/{beneficiaryId}`
- `GET /api/v1/notifications`, `PATCH /api/v1/notifications/{id}/read`

### E-Receipts & E-Statements (QuestPDF)
- `GET /api/v1/receipts`, `GET /api/v1/receipts/{receiptId}`, `GET /api/v1/receipts/{receiptId}/pdf`
- `GET /api/v1/reports/statement/pdf?fromDate=YYYY-MM-DD&toDate=YYYY-MM-DD`

---

## 7. Quick Demo Credentials

| Account Type | Username | Password | Account Number |
|---|---|---|---|
| Asaan Digital | `shayan_0001` | `t4&o8XrW$FmN@z` | `101000000001` |
| Current | `arslan_0251` | `*&x8VL5!GEwojQ` | `102000000251` |
| Saving | `wahab_0501` | `4V4@H*8wStsXp^` | `103000000501` |
| Freelancer Digital | `salman_0751` | `@R%K48rK7ygLP$` | `104000000751` |

For a full step-by-step Swagger & Postman walkthrough, see [TESTING_GUIDE.md](TESTING_GUIDE.md).
