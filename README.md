# CliniSys

An open-source clinic management system for small to medium medical practices. CliniSys handles patient records, doctor profiles, and appointment scheduling through a clean web interface — all self-hosted with Docker.

![License](https://img.shields.io/badge/license-Apache%202.0-blue) ![.NET](https://img.shields.io/badge/.NET-8-purple) ![React](https://img.shields.io/badge/React-18-blue)

---

## What it does

CliniSys gives a clinic everything it needs to manage its day-to-day operations:

- **Patient records** — register patients with personal details, date of birth, contact info, notes, and a linked health plan
- **Health plans** — maintain a shared catalog of health/insurance plans and link each patient to one, with their membership number
- **Doctor profiles** — link doctor accounts to their specialty, and set each one's weekly working hours and time off
- **Appointment types** — define the kinds of visit the clinic offers, each with a default duration and a color, to speed up booking and tell them apart on the calendar
- **Appointment scheduling** — book, reschedule, cancel, and track appointments on a day/week/month calendar view, with guardrails against past dates, out-of-hours slots, and times when the doctor isn't available
- **Check-in and waiting room** — check patients in when they arrive, record when each visit starts and ends, and see on the dashboard who is waiting and for how long
- **Appointment reminders** — email patients before their appointments, in the clinic's language, and see on each appointment whether the reminder was sent
- **Reports** — follow the no-show rate, cancellation rate, and occupancy by period and doctor, and find past appointments that never got an outcome
- **User management** — create Staff and Doctor accounts, reset passwords, and deactivate users
- **Clinic settings** — configure the clinic's name, contact details, and logo, its working hours, open days, and time zone, and the appointment reminders
- **Account settings** — each user can set their own profile picture, display language, and color theme

### Who it is for

The system has three roles:

| Role | Access |
|---|---|
| **Admin** | Full access — manages users, clinic settings, appointment types, patients, doctors, health plans, appointments, and reports |
| **Staff** | Manages patients, health plans, doctors' availability, and appointments, checks patients in, and views the reports |
| **Doctor** | Views their own appointment calendar, waiting room, working hours, time off, and report figures, and starts and finishes their own visits |

Patients are records only — they do not have login accounts.

---

## Tech stack

**Backend**
- .NET 8 / C# 12 — Clean Architecture (Domain → Application → Infrastructure → API)
- CQRS with MediatR + FluentValidation
- Entity Framework Core 8 + PostgreSQL 16
- OpenIddict 5 — OAuth 2.0 password flow, JWT tokens
- ASP.NET Core Identity
- MailKit — appointment reminders by email
- Serilog — structured logging to console and a rolling file

**Frontend**
- React 18 + TypeScript, Vite
- Tailwind CSS + Shadcn/UI components
- FullCalendar — interactive appointment calendar
- React Hook Form + Yup validation
- react-i18next — English, Brazilian Portuguese, and Spanish

**Infrastructure**
- Docker + Docker Compose
- nginx reverse proxy (production)

---

## Quick start (Docker)

The fastest way to run CliniSys is with Docker Compose. You need Docker Engine 24+ with Compose v2.

```bash
git clone https://github.com/willianbrecher/clinisys.git
cd clinisys

cp .env.example .env
# Open .env and set a strong POSTGRES_PASSWORD

docker compose up -d --build
```

Once the containers are healthy:

- **App** → http://localhost:3000
- **API** → http://localhost:8080

Default admin credentials: `admin@clinisys.local` / `Admin@12345`
**Change the admin password after first login.**

> **Before letting other machines reach CliniSys**, put it behind a reverse proxy that provides HTTPS.
> The containers only speak HTTP, so without one, passwords and patient data travel unencrypted.

To stop:
```bash
docker compose down

# Also remove the database volume (deletes all data):
docker compose down -v
```

### Logs

The API logs to the container's stdout (`docker compose logs -f api`) and to a rolling daily
file kept in the `api-logs` volume — mounted at `/app/logs`, 14 files retained. Override the
path with `LOG_FILE_PATH`.

### Appointment reminders

CliniSys can email patients before their appointments. To use it:

1. Set `EMAIL_HOST` and `EMAIL_FROM_ADDRESS` in `.env`, plus `EMAIL_USERNAME` and `EMAIL_PASSWORD` if
   your mail provider asks for a login. The defaults, port 587 with `StartTls`, suit most providers;
   for port 465, set `EMAIL_SECURITY=Tls`.
2. Apply the changes with `docker compose up -d`.
3. As Admin, enter the clinic name in the clinic settings and turn reminders on. They are off by default.

Turning them on also reminds patients whose appointments are already inside the chosen period. To try
your mail server first, set the period to 1 hour and book an appointment for yourself a little more than
an hour ahead. "Sent" means that the mail server accepted the message; it may still bounce later.

---

## Development setup (hot reload)

For local development with live reload on both the API and the frontend.

**Prerequisites:** .NET 8 SDK, Node.js 20+, Docker

### 1. Start PostgreSQL and Mailpit

```bash
cp .env.example .env
docker compose -f docker-compose.dev.yml up -d
```

Mailpit catches every email the API sends in development, so none reaches a real patient. Read them at
http://localhost:8025. This is set in `appsettings.Development.json`; the `EMAIL_*` variables only apply
to Docker.

### 2. Start the API

```bash
cd backend/src/CliniSys.Api
export ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=clinisys;Username=clinisys;Password=changeme"
dotnet run
```

Use the database name, user and password from your `.env`. Without this variable, the API connects as
`postgres` / `postgres`.

API: http://localhost:5110 · Swagger: http://localhost:5110/swagger

The API auto-applies migrations and seeds the admin account on first run.

On macOS, the system may ask to let the API use a key named "OpenIddict Server…". These are local
development certificates that sign the logins, so allow it; logging in fails with an error 500 otherwise.

### 3. Start the frontend

```bash
cd frontend
npm install
npm run dev
```

App: http://localhost:5173

The Vite dev server proxies `/api` and `/connect` to the backend automatically. If your API runs on a different port, set `VITE_BACKEND_URL` in `.env` (e.g. `VITE_BACKEND_URL=http://localhost:5000`).

---

## Environment variables

Copy `.env.example` to `.env` and adjust as needed:

| Variable | Description | Default |
|---|---|---|
| `POSTGRES_USER` | Database user | `clinisys` |
| `POSTGRES_PASSWORD` | Database password | `changeme` |
| `POSTGRES_DB` | Database name | `clinisys` |
| `AUTH_DISABLE_TRANSPORT_SECURITY` | Lets users log in over HTTP. The Docker setup needs `true`, with a reverse proxy providing HTTPS when other machines can reach it | `true` |
| `CORS_ALLOWED_ORIGINS` | Comma-separated list of origins allowed to call the API (e.g. the deployed frontend URL) | `http://localhost:5173` |
| `LOG_FILE_PATH` | Path inside the container for the rolling API log file; the date is inserted before `.log` | `/app/logs/clinisys-.log` |
| `EMAIL_HOST` | Mail server for appointment reminders; leave empty to run without email | — |
| `EMAIL_PORT` | Mail server port | `587` |
| `EMAIL_SECURITY` | `StartTls`, `Tls` or `None` (unencrypted) | `StartTls` |
| `EMAIL_USERNAME` | Mail server login, if required | — |
| `EMAIL_PASSWORD` | Mail server password, if required | — |
| `EMAIL_FROM_ADDRESS` | Address the reminders are sent from | — |
| `VITE_BACKEND_URL` | Backend URL for the Vite dev proxy | `http://localhost:5110` |

---

## Project structure

```
clinisys/
├── backend/
│   └── src/
│       ├── CliniSys.Domain/          # Entities and enums
│       ├── CliniSys.Application/     # CQRS handlers, validators, interfaces
│       ├── CliniSys.Infrastructure/  # EF Core, repositories, Identity, seeds
│       └── CliniSys.Api/             # Controllers, middleware, Program.cs
└── frontend/
    └── src/
        ├── api/                      # Axios clients and typed API calls
        ├── auth/                     # Auth context and protected routes
        ├── features/                 # One folder per page/feature
        │   ├── appointments/
        │   ├── appointmentTypes/
        │   ├── patients/
        │   ├── healthPlans/
        │   ├── doctors/
        │   ├── users/
        │   ├── settings/
        │   ├── dashboard/
        │   ├── reports/
        │   └── account/
        └── components/               # Shared layout and UI components
```

---

## Seeding and extending

The seed pipeline runs on every startup and is idempotent. To add your own seed data:

1. Create a class implementing `IDataSeeder` in `CliniSys.Infrastructure/Persistence/Seeds/`
2. Set an `Order` value (higher runs later)
3. Register it: `services.AddScoped<IDataSeeder, YourSeeder>()`

The `AdminUserSeeder` (Order 1) is the built-in example.

---

## License

Apache License 2.0 — see [LICENSE](LICENSE).