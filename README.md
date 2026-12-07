# caduun_hotel — Hotel Management System

A clean, modern, and responsive Hotel Management System built with **ASP.NET Core 10 MVC**, **Bootstrap 5** (dark-blue executive theme), **Entity Framework Core**, **ASP.NET Core Identity**, and **Supabase PostgreSQL**, ready for **GitHub** and **Render.com** deployment.

## Modules Included

1. **Dashboard** — Live occupancy KPIs, 7-day revenue chart, room status distribution, live room board, arrivals/departures, recent payments, and housekeeping queue.
2. **Room Management** — Room directory, floor/status/type filtering, quick status transitions, and room history.
3. **Room Types** — Room categories, base nightly rates, max occupancy, and amenities.
4. **Reservations / Bookings** — Booking creation with date-overlap protection, automatic pricing/tax calculation, edit, and cancel flows.
5. **Check-In** — Expected arrivals desk and immediate Walk-In Check-In with optional initial deposit.
6. **Check-Out** — Active guest checkout settlement, extra charges, final payment recording, and automatic turnover housekeeping task creation.
7. **Customer Management** — Guest directory, VIP tagging, document tracking, and lifetime stay history.
8. **Housekeeping** — Task board with priority, staff assignment, status workflow (`Pending` -> `InProgress` -> `Completed` -> `Verified`), and automatic room readiness updates.
9. **Payments & Billing** — Payment recording, method filtering, refunds, and printable receipts.
10. **Reports** — Date-range operational & financial metrics (Net Revenue, Occupancy %, ADR, RevPAR), breakdown tables, print view, and CSV export.
11. **User Management** — Role-based staff administration (`Admin`, `Manager`, `Receptionist`, `Housekeeper`).
12. **Settings** — Hotel branding, contact info, currency, default tax rate, and check-in/out times.

## Demo Accounts (Seeded Automatically)

| Role | Email | Password |
|---|---|---|
| Admin | `admin@caduunhotel.com` | `Admin@12345` |
| Manager | `manager@caduunhotel.com` | `Manager@12345` |
| Receptionist | `reception@caduunhotel.com` | `Staff@12345` |
| Housekeeper | `housekeeping@caduunhotel.com` | `Staff@12345` |

## Local Setup with Supabase PostgreSQL

1. Create a Supabase project and copy the PostgreSQL connection string (Direct or Session Pooler URI/parameters).
2. Set your connection string in `caduun_hotel/appsettings.Development.json` (git-ignored) or via User Secrets:

```powershell
cd caduun_hotel
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=db.YOUR_REF.supabase.co;Port=5432;Database=postgres;Username=postgres;Password=YOUR_PASSWORD;SSL Mode=Require;Trust Server Certificate=true;"
```

3. Apply the EF Core Code-First migrations (or simply run the app, which runs `MigrateAsync()` on startup):

```powershell
dotnet ef database update
dotnet run
```

## GitHub & Render.com Deployment

1. Initialize and push to GitHub:

```powershell
git init
git add .
git commit -m "Initial commit: caduun_hotel HMS"
git branch -M main
git remote add origin https://github.com/<your-username>/caduun_hotel.git
git push -u origin main
```

2. Deploy on **Render.com**:
   - Create a **New Web Service** (or Blueprint using `render.yaml`) connected to your GitHub repository.
   - Runtime: **Docker** (`./Dockerfile`).
   - Health Check Path: `/health`.
   - Environment Variable: set `DATABASE_URL` to your Supabase PostgreSQL connection URI (e.g. `postgresql://postgres.<ref>:<password>@aws-0-<region>.pooler.supabase.com:5432/postgres`).
   - Note: For Render's IPv4 network, use Supabase's **Session Pooler** connection string (`port 5432` or `6543` on `pooler.supabase.com`) so IPv4 connectivity succeeds cleanly.
