# ARUM Bank API — Swagger & Postman Testing Guide

## 1. Prerequisites
1. **SQL Server:** `BankingSystem` database running with:
   - [update_user_passwords.sql](file:///d:/web%20developmenet/update_user_passwords.sql) executed (1,000 BCrypt hashes)
   - [07_backend_additions.sql](file:///d:/web%20developmenet/ArumBank/sql/07_backend_additions.sql) executed (`StudentDeclaration` + `dbo.RefreshToken`)
2. **Redis:** Running on `localhost:6379`
3. **User Secrets** (already configured on your machine):
   - `Jwt:SigningKey`
   - `Supabase:ProjectUrl` & `Supabase:ServiceRoleKey` (bucket `banking-docs`, private)
4. **Run API:**
   ```powershell
   cd "d:\web developmenet\ArumBank\src\ArumBank.API"
   dotnet run
   ```
   - **Swagger UI:** `http://localhost:5159/swagger`
   - **Health Checks:** `http://localhost:5159/health/live` and `http://localhost:5159/health/ready`

---

## 2. Demo Users (One per Account Type)
| Account Type | Username | Password | Account Number |
|---|---|---|---|
| Asaan Digital | `shayan_0001` | `t4&o8XrW$FmN@z` | `101000000001` |
| Current | `arslan_0251` | `*&x8VL5!GEwojQ` | `102000000251` |
| Saving | `wahab_0501` | `4V4@H*8wStsXp^` | `103000000501` |
| Freelancer Digital | `salman_0751` | `@R%K48rK7ygLP$` | `104000000751` |

---

## 3. Swagger UI Walkthrough
1. Call `POST /api/v1/auth/login` with any demo user above.
2. Copy `accessToken` from the response.
3. Click **Authorize** (top-right in Swagger UI) and paste **only** the `accessToken` (Swagger adds `Bearer ` automatically).
4. Test key endpoints:
   - **Lookups (Cached + ETag):** `GET /api/v1/lookups/all`, `GET /api/v1/lookups/cities/1`
   - **Dashboard & Polymorphic Profile:** `GET /api/v1/dashboard`, `GET /api/v1/profile`
   - **Transactions (Pagination/Filter/Sort):** `GET /api/v1/transactions?page=1&pageSize=10&direction=Debit`
   - **Transfer (Idempotency-Key required):** `POST /api/v1/transactions/transfer` with header `Idempotency-Key: <new-guid>`
   - **RBAC check:** Log in as `shayan_0001` (`Asaan Digital`) and call `POST /api/v1/loans/apply` or `POST /api/v1/chequebooks/request` → returns `403 Forbidden`. Log in as `arslan_0251` (`Current`) → allowed.
   - **ABAC check:** Try `GET /api/v1/receipts/{otherUsersReceiptId}` → returns `403 Forbidden`.
   - **Optimistic Concurrency:** Copy `rowVerBase64` from `GET /api/v1/profile`, send a stale value to `PUT /api/v1/profile/contact` → returns `409 Conflict`.
   - **QuestPDF E-Receipts & E-Statements:**
     - `GET /api/v1/receipts` → pick a `receiptId` → `GET /api/v1/receipts/{receiptId}/pdf`
     - `GET /api/v1/reports/statement/pdf?fromDate=2025-01-01&toDate=2026-12-31`

---

## 4. Fresh Sign-Up + 1-Minute OTP + Supabase KYC Flow
1. `POST /api/v1/auth/signup` (`multipart/form-data`):
   - Fill personal fields, `CurrentCityId` (e.g. `1`), `AccountType` (`Asaan Digital`, `Current`, `Saving`, or `Freelancer Digital`), and attach `CnicFront`, `CnicBack` (plus `BusinessProof` for Current, `SalarySlip`/`JobLetter` or `StudentDeclaration` for Saving, or `FreelanceContract` for Freelancer).
   - Files upload directly to Supabase private bucket `banking-docs` under `kyc/{CustomerId}/...`.
   - Check the API console/Serilog output for `[DEV EMAIL FALLBACK] OTP for ...: 123456` (if SMTP is not configured).
2. `POST /api/v1/auth/verify-otp` within **60 seconds** with `{ "customerId": <id>, "otpCode": "123456" }` → activates account, posts initial deposit, and returns JWT + Refresh Token.
3. `GET /api/v1/documents` → copy `documentId` → `GET /api/v1/documents/{documentId}/signed-url` → open the returned 5-minute Supabase Signed URL in a browser to view the uploaded PDF.
