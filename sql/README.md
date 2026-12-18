# ARUM Bank — SQL Scripts Execution Guide

Run these scripts in **SQL Server Management Studio (SSMS)** in the order below against your local SQL Server instance (`BankingSystem` database).

| Order | Script | Purpose | Re-runnable? |
|---:|---|---|---|
| 1 | `Database.sql` | Creates tables, lookup seed data, views (`vw_*`), functions (`fn_*`), triggers, stored procedures (`usp_*`), and seeds 1,000 demo users. | Guarded |
| 2 | `update_user_passwords.sql` | Assigns unique 14-character strong passwords (hashed with BCrypt `$2b$10$...`) to all 1,000 seeded users in `dbo.UserLogin`. | Yes |
| 3 | `07_backend_additions.sql` | Incremental backend patch: adds `'StudentDeclaration'` to `dbo.KYCDocument` CHECK constraint and creates `dbo.RefreshToken`. | Yes |

> **Note:** Entity Framework Core is configured as **Database-First** — never run `ef migrations add` or `ef database update` against this schema.
