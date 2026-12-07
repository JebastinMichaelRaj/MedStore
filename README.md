# Medical Store Management
Stock, billing, expiry alerts and suppliers for a pharmacy.

**Status:** this code has not been compiled or run against SQL Server.

## Stack
.NET 10 LTS, ASP.NET Core Razor Pages, EF Core 10 (SQL Server), Identity, Bootstrap 5 (CDN, needs internet).

## Setup
1. Install the .NET 10 SDK and SQL Server (LocalDB, Express or full).
2. Set `ConnectionStrings:Default` in `src/appsettings.json`.
3. `dotnet restore`
4. `dotnet build`
5. `dotnet run --project src`, then open the URL shown. For HTTPS run `dotnet dev-certs https --trust` once.

The database and seed data are created on first run (`EnsureCreated`). No migrations are included, so do **not** run `dotnet ef database update` as is.
To switch to migrations: drop the database, replace `EnsureCreatedAsync` with `MigrateAsync` in `Data/AppDb.cs`, then run
`dotnet ef migrations add Initial --project src` and `dotnet ef database update --project src` (needs the `dotnet-ef` tool).

## Logins (change before real use)
Password for all: `Admin#12345` (`Seed:Password`).

| Account | Medicines | Delete medicine | Suppliers | Billing and alerts |
|---|---|---|---|---|
| admin@medstore.local | edit | yes | yes | yes |
| pharmacist@medstore.local | edit | no | yes | yes |
| cashier@medstore.local | view | no | no | yes |

## Structure
`src/Models` entities, `src/Data` DbContext and seed, `src/Services` billing behind `IBillingService`, `src/Pages` UI and page models, `src/wwwroot` assets.
Simple CRUD uses the DbContext directly from page models.

## Modules
- Medicines: add, edit, delete, search, sort, paging.
- Billing: up to 8 lines, tax from `Billing:TaxPercent`; stock and invoice commit in one transaction; printable invoices.
- Alerts (home page): expired, expiring (`Alerts:ExpiryDays`) and low stock.
- Suppliers: records, linked to medicines.

## Not included
EF migrations, supplier purchase history, a user management screen, automated tests.


