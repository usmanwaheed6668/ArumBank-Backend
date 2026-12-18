# ARUM Bank API (.NET 10)

Clean Architecture ASP.NET Core Web API (.NET 10 / C# 14) for ARUM Bank, integrated with SQL Server (`BankingSystem`), Redis, Supabase Storage (`banking-docs`), MailKit SMTP, and QuestPDF.

---

## Architecture

```text
ArumBank.slnx
├── src/
│   ├── ArumBank.Domain/           # Entities, enums, domain exceptions, abstractions & interfaces
│   ├── ArumBank.Application/      # DTOs, FluentValidation, XSS sanitizer, strategy contracts, IOptions
│   ├── ArumBank.Infrastructure/   # EF Core (Database-First), Dapper, Redis, Supabase, MailKit, QuestPDF
│   └── ArumBank.API/              # Controllers, RBAC/ABAC policies, rate limiting, middlewares, Swagger
└── sql/
    ├── Database.sql               # Base schema, lookups, views, triggers, stored procedures, seeders
    ├── update_user_passwords.sql  # BCrypt password hashes for seeded users
    └── 07_backend_additions.sql   # StudentDeclaration constraint + dbo.RefreshToken
```

---

## Prerequisites

- .NET 10 SDK
- Microsoft SQL Server (`BankingSystem`)
- Redis (`localhost:6379`)
- Supabase private storage bucket (`banking-docs`)

---

## Setup

1. **Database:** Run scripts in `sql/` in order (`Database.sql` → `update_user_passwords.sql` → `07_backend_additions.sql`). See [sql/README.md](sql/README.md).
2. **User Secrets:**
   ```powershell
   cd src/ArumBank.API
   dotnet user-secrets init
   dotnet user-secrets set "Jwt:SigningKey" "<32+-char-secret>"
   dotnet user-secrets set "Supabase:ProjectUrl" "<supabase-project-url>"
   dotnet user-secrets set "Supabase:ServiceRoleKey" "<supabase-service-role-key>"
   ```
   *(Optional SMTP: `Email:Host`, `Email:Username`, `Email:Password`. In Development, OTPs are logged when SMTP is unset.)*
3. **Run:**
   ```powershell
   dotnet run
   ```
   - Swagger UI: `http://localhost:5159/swagger`
   - Health Checks: `/health/live`, `/health/ready`

---

## Key Features & Security

- **Auth:** JWT Bearer (15 min) + Refresh Token Rotation with reuse detection + Redis `jti` logout blacklist.
- **OTP & KYC:** `multipart/form-data` signup, 60-second Redis + SQL (`dbo.VerificationCode`) Email OTP, and Supabase private bucket uploads + 5-min signed URLs.
- **Authorization:** RBAC policies (`CanRequestLoan`, `CanRequestChequeBook`) + ABAC ownership enforcement (`403 Forbidden` on cross-user access).
- **Data Access:** Dapper for stored procedures (`usp_*`), views (`vw_*`), and TVFs (`fn_*`); EF Core for LINQ pagination/filtering/sorting and `RowVer` optimistic concurrency (`409 Conflict`).
- **Protection:** `Idempotency-Key` header on financial mutations, rate limiting (`AuthPolicy`, `TransactionPolicy`, `GeneralPolicy`), FluentValidation + XSS sanitization, security headers, and RFC 7807 `ProblemDetails`.

---

## API Endpoints

- **Auth:** `POST /api/v1/auth/{signup,verify-otp,resend-otp,login,refresh,logout}`
- **Lookups (Redis-cached + ETag):** `GET /api/v1/lookups/all` and individual lookup routes
- **Profile & Docs:** `GET /api/v1/dashboard`, `GET /api/v1/profile`, `PUT /api/v1/profile/contact`, `GET /api/v1/documents`, `GET /api/v1/documents/{id}/signed-url`, `POST /api/v1/documents/upload`
- **Transactions:** `GET /api/v1/transactions`, `POST /api/v1/transactions/{transfer,deposit,withdraw}`
- **Payments:** `/api/v1/bills/{unpaid,pay}`, `/api/v1/topups`, `/api/v1/donations`, `/api/v1/investments`
- **Loans & Banking:** `/api/v1/loans`, `/api/v1/cards`, `/api/v1/chequebooks`, `/api/v1/cheques/{id}/clear`, `/api/v1/beneficiaries`, `/api/v1/notifications`
- **PDF Reports (QuestPDF):** `GET /api/v1/receipts`, `GET /api/v1/receipts/{id}`, `GET /api/v1/receipts/{id}/pdf`, `GET /api/v1/reports/statement/pdf`
