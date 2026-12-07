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




<img width="1100" height="640" alt="7-suppliers" src="https://github.com/user-attachments/assets/46386e34-81ce-45c7-9fa5-8fb35a57d5fe" />
<img width="1100" height="640" alt="6-expiry-filter" src="https://github.com/user-attachments/assets/860779fc-a115-439a-9f35-a0c2b4afd43e" />
<img width="1100" height="640" alt="5-invoice" src="https://github.com/user-attachments/assets/944d6b22-e645-4863-a63d-af5bcb14f007" />
<img width="1100" height="640" alt="4-billing" src="https://github.com/user-attachments/assets/73a0bc69-f2f8-4c49-9de2-cc6fcb30abcc" />
<img width="1100" height="640" alt="3-medicine-form" src="https://github.com/user-attachments/assets/6a9510eb-66a6-4d9a-8158-9f4f46672baf" />
<img width="1100" height="640" alt="2-medicine-list" src="https://github.com/user-attachments/assets/086c5a20-c77f-4f9f-89cc-f0949afaa4dc" />
<img width="1100" height="640" alt="1-dashboard" src="https://github.com/user-attachments/assets/313d6aff-66f9-430d-8b69-4fea8ab99cc4" />

