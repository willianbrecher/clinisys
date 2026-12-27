# No-show and Occupancy Report Implementation Plan

> Implement task-by-task, in order. Steps use checkbox (`- [ ]`) syntax for tracking. **Merge each
> task's PR before starting the next.**

**Goal:** A report with no-show rate, cancellation rate and occupancy, by period and doctor (#73).
Spec: `docs/superpowers/specs/2026-12-27-no-show-occupancy-report.md`.

**Tech Stack:** .NET 8/C# 12, EF Core and NUnit (Task 1); React and TypeScript (Task 2). No new
dependencies and no migration.

## Global Constraints

- Three PRs, all `Refs #73`. Close #73 by hand once all have merged.
- Label `enhancement` for code and `documentation` for docs, assignee `willianbrecher`.
- XML doc comments on public backend types, as in the surrounding code. No other comments unless they
  explain a non-obvious WHY.

---

### Task 0: Docs PR

**Branch:** `feature/73-no-show-occupancy-report-spec`

- [x] Commit the spec and this plan, then open the PR with label `documentation`.

---

### Task 1: Backend

**Branch:** `feature/73-no-show-occupancy-report-backend`

**Files** (under `backend/src` unless noted):
- Add: `CliniSys.Application/Common/Scheduling/OccupancyCalculator.cs`
- Add: `CliniSys.Application/Queries/Reports/GetAppointmentReport/` (query, validator, handler, models)
- Add: `Common/Interfaces/Repositories/IReportRepository.cs` and its implementation in
  `CliniSys.Infrastructure`; register it in the DI extensions
- Add: `CliniSys.Api/Controllers/ReportsController.cs`
- Add: `CliniSys.Api/Extensions/ActingDoctor.cs`; modify `AppointmentsController.cs` to use it
- Tests: `backend/test/CliniSys.Application.Tests/Reports/`

- [x] **Step 1: Available and booked time, tests first**

`OccupancyCalculator` receives plain data (dates, opening hours, working periods, time off and booked
intervals) and returns booked and available minutes, following spec §4:

1. For each date, take the working periods of that weekday, or the opening hours when the doctor has no
   periods at all. Keep only what is inside the opening hours, and nothing on closed days.
2. Subtract time off, which may overlap or cross midnight.
3. Booked minutes are the union of the booked intervals. Available minutes are the union of those and
   the result of step 2.

A doctor who has periods, but none on that weekday, has no available time that day.

- [x] **Step 2: Repository**

`IReportRepository` has read-only queries, all with `AsNoTracking`:

- Doctor, start, duration and status of the appointments that start in the period. A projection, without
  loading patients.
- Date of the first appointment of each doctor.
- Doctors with their names, and working periods and time off for **all** of them at once. The existing
  availability repository loads one doctor at a time, which would mean two queries for each.
- The 50 oldest appointments with no outcome, with what `AppointmentModel` needs.

Ranges use `StartsAt >= from` and `StartsAt < to + 1 day`, tagged UTC like the stored wall-clock times.

- [x] **Step 3: Query and handler, tests first**

- The validator covers missing dates, order and the 366 days. The handler checks "yesterday" with
  `IClinicClock` and throws a `ValidationException` that has a failure in it, because the middleware only
  returns the messages in `Errors`.
- Rates are `double?` between 0 and 1, `null` when there is nothing to divide by. The browser formats
  them.
- Totals are summed from the doctors' counts and minutes, and the rates are calculated from those sums.
- An active doctor counts from the date of their first appointment, or from the start of the period if
  that is later. Without any appointment by the end of the period, they are left out, unless the report
  is filtered by them.

- [x] **Step 4: Controller**

`GET /api/reports/appointments`. Move `TryGetActingDoctorId` out of `AppointmentsController` so both
controllers share it, without changing what it does.

- [x] **Step 5: Verify**

Run `dotnet test`. Then, against a local PostgreSQL with the real API:

- A small set of known data, with every figure worked out by hand beforehand.
- Appointments at 00:00 on the first day and 23:59 on the last count; the ones just outside don't.
- Admin, Staff, a doctor asking for another doctor, a doctor account without a linked doctor, and no
  login.
- With the clinic in `Asia/Tokyo`, "yesterday" follows the clinic and not the server.
- A year with 20,000 appointments and 20 doctors answers in under 2 seconds.

- [x] **Step 6: Open the PR**

---

### Task 2: Frontend

**Branch:** `feature/73-no-show-occupancy-report-frontend`

**Files** (under `frontend/src`):
- Add: `api/reports.ts`; modify `api/types.ts`
- Add: `features/reports/ReportsPage.tsx`, `ReportFigures.tsx`, `reportPeriod.ts`
- Modify: `App.tsx`, `components/AppLayout.tsx`
- Modify: `features/appointments/AppointmentsPage.tsx` (going back to the report)
- Modify: `locales/{en-US,pt-BR,es-ES}/translation.json`

- [x] **Step 1: API layer and period**

`reportPeriod.ts` turns each preset into dates, counting from yesterday in the clinic's `timeZoneId`.
Wait for the clinic settings before the first request, or the browser's date could ask for a day the API
rejects.

- [x] **Step 2: Page and filters**

- Keep the preset or dates and the doctor in the address (`useSearchParams`). Ignore values there that
  aren't valid.
- Chosen dates are only requested once both are filled in and in order. The date fields don't accept
  days after yesterday.
- Ignore answers that arrive after a newer request, and dim the old figures while loading.

- [x] **Step 3: Figures**

Rate cards, totals, the table by doctor and its mobile version. An empty rate shows a dash and why, such
as "no finished appointments". Format percentages with `Intl.NumberFormat`.

- [x] **Step 4: Appointments with no outcome**

Each opens the existing form with the appointment in the navigation state, as the list does, and closing
or saving goes back to the report with the same filters. When there are more than 50, say how many are
shown.

- [x] **Step 5: Locales** — identical keys in the three bundles.

- [x] **Step 6: Verify**

```bash
npm run lint
```

```bash
npm run build
```

Then, in the browser, against the real API:

- The figures match the ones worked out by hand in Task 1.
- Every preset, chosen dates, the doctor filter, reloading the page and the browser's back button.
- Changing the filter quickly while the API is slow never shows the earlier choice's figures.
- Correcting an appointment takes it off the list and changes the rates.
- A doctor sees only their own figures, with no doctor filter and no table by doctor.
- A period without appointments, and the API down.
- The three languages, both themes and mobile width.

- [x] **Step 7: Open the PR**

---

## Closing

- [x] Close #73 by hand after the three PRs merge.
- [x] Update the spec's status, this plan's checkboxes and the README (features and what each role can
  do), and add any deviation to the spec.
