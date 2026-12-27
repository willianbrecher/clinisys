# Per-Doctor Availability and Time Off Implementation Plan

> Implement task-by-task, in order. Steps use checkbox (`- [ ]`) syntax for tracking. **Merge
> Task 1's PR before starting Task 2** — the frontend has nothing to call until then.

**Goal:** Give each doctor a weekly schedule and time off, and reject appointments outside them
(#68).
Spec: `docs/superpowers/specs/2026-12-26-doctor-availability.md`.

**Tech Stack:** .NET 8/C# 12, EF Core and NUnit (Task 1); React 18, TypeScript, Yup and
FullCalendar (Task 2).

## Global Constraints

- Three PRs, all `Refs #68`: docs, backend, frontend. Close #68 by hand once all have merged.
- Label `enhancement` (the repo has no `feature` label), assignee `willianbrecher`.
- Times are clinic wall-clock values. Never convert them, and never send an offset to the browser.
- XML doc comments on public backend types, as in the surrounding code. No other comments unless
  they explain a non-obvious WHY.

## Prerequisite

- [x] **The appointment display bug in spec §8 is fixed and merged** ([#74](https://github.com/willianbrecher/clinisys/issues/74)). It blocks Task 2 only;
  Task 1 can start before it.

---

### Task 0: Docs PR

**Branch:** `feature/68-doctor-availability-spec`

- [x] Commit the spec and this plan, then open the PR with label `documentation`.

---

### Task 1: Backend

**Branch:** `feature/68-doctor-availability-backend`

**Files** (under `backend/src` unless noted):
- Add: `CliniSys.Domain/Entities/{DoctorWorkingPeriod,DoctorTimeOff}.cs`
- Add: `CliniSys.Application/Common/Scheduling/DoctorAvailabilityPolicy.cs`
- Add: `CliniSys.Application/Common/Interfaces/Repositories/IDoctorAvailabilityRepository.cs`
- Add: `CliniSys.Application/Commands/DoctorAvailability/{ReplaceWorkingPeriods,CreateTimeOff,DeleteTimeOff}/`
- Add: `CliniSys.Application/Queries/DoctorAvailability/{GetDoctorAvailability,GetAffectedAppointments}/`
- Add: `CliniSys.Infrastructure/Persistence/Repositories/DoctorAvailabilityRepository.cs`
- Add: `CliniSys.Api/Controllers/DoctorAvailabilityController.cs` and `Requests/DoctorAvailability/`
- Add: migration `AddDoctorAvailability` (generated)
- Modify: `AppDbContext.cs`, `Infrastructure/DependencyInjection.cs`
- Modify: `IAppointmentRepository.cs`, `AppointmentRepository.cs`
- Modify: `CreateAppointmentCommandHandler.cs`, `RescheduleAppointmentCommandHandler.cs`
- Tests: `backend/test/CliniSys.Application.Tests/{DoctorAvailability,Appointments,TestSupport}/`

- [x] **Step 1: Entities and EF configuration**

Add both entities from spec §5.1. In `AppDbContext`, add the two `DbSet`s, move the `utcKind`
converter above the `Appointment` block so both blocks share it, and configure:

```csharp
builder.Entity<DoctorWorkingPeriod>(e =>
{
    e.HasKey(p => p.Id);
    e.HasIndex(p => p.DoctorId);
    e.HasOne<Doctor>().WithMany().HasForeignKey(p => p.DoctorId).OnDelete(DeleteBehavior.Cascade);
});

builder.Entity<DoctorTimeOff>(e =>
{
    e.HasKey(t => t.Id);
    e.HasIndex(t => new { t.DoctorId, t.StartsAt });
    e.HasOne<Doctor>().WithMany().HasForeignKey(t => t.DoctorId).OnDelete(DeleteBehavior.Cascade);
    e.Property(t => t.StartsAt).HasConversion(utcKind);
    e.Property(t => t.EndsAt).HasConversion(utcKind);
    e.Property(t => t.Reason).HasMaxLength(200);
});
```

- [x] **Step 2: Policy, tests first**

Write `DoctorAvailabilityPolicyTests` with the cases in spec §7, see them fail, then add:

```csharp
public static class DoctorAvailabilityPolicy
{
    public static void EnsureAvailable(
        DateTime startsAt, int durationMinutes,
        IReadOnlyCollection<DoctorWorkingPeriod> periods,
        IReadOnlyCollection<DoctorTimeOff> timeOff)
    {
        var endsAt = startsAt.AddMinutes(durationMinutes);

        var works = periods.Count == 0 || periods.Any(p =>
            p.DayOfWeek == startsAt.DayOfWeek
            && startsAt >= startsAt.Date.Add(p.StartTime.ToTimeSpan())
            && endsAt <= startsAt.Date.Add(p.EndTime.ToTimeSpan()));
        if (!works)
            throw new ConflictException("The doctor does not work at that time.");

        if (timeOff.Any(t => startsAt < t.EndsAt && endsAt > t.StartsAt))
            throw new ConflictException("The doctor is on time off at that time.");
    }
}
```

- [x] **Step 3: Repositories**

`IDoctorAvailabilityRepository`, registered in `DependencyInjection.cs`:

```csharp
Task<List<DoctorWorkingPeriod>> GetWorkingPeriodsAsync(Guid doctorId, CancellationToken ct = default);
Task ReplaceWorkingPeriodsAsync(Guid doctorId, IEnumerable<DoctorWorkingPeriod> periods, CancellationToken ct = default);
Task<List<DoctorTimeOff>> GetTimeOffAsync(Guid doctorId, DateTime from, DateTime to, CancellationToken ct = default);
Task<DoctorTimeOff?> GetTimeOffByIdAsync(Guid doctorId, Guid id, CancellationToken ct = default);
Task AddTimeOffAsync(DoctorTimeOff timeOff, CancellationToken ct = default);
void RemoveTimeOff(DoctorTimeOff timeOff);
Task<int> SaveChangesAsync(CancellationToken ct = default);
```

- `ReplaceWorkingPeriodsAsync` stages the removal and the inserts. One `SaveChangesAsync` then
  applies both in a single transaction.
- `GetTimeOffAsync` filters with `t.StartsAt < to && t.EndsAt > from`.
- Order periods by weekday and start time, and time off by start.

Add `GetActiveByDoctorInRangeAsync` to the appointment repository. Appointments last at most 480
minutes, so query from `from.AddMinutes(-480)` to `to`, then filter on the exact end time in memory.
This avoids depending on SQL translation of a per-row `AddMinutes`.

- [x] **Step 4: Enforce the policy when booking**

Inject `IDoctorAvailabilityRepository` into both appointment handlers. After the clinic-hours check
and before the overlap check:

```csharp
var periods = await _availability.GetWorkingPeriodsAsync(doctorId, cancellationToken);
var timeOff = await _availability.GetTimeOffAsync(doctorId, startsAt, endsAt, cancellationToken);
DoctorAvailabilityPolicy.EnsureAvailable(startsAt, durationMinutes, periods, timeOff);
```

Reschedule uses `appointment.DoctorId`. Update both test fixtures so the substitute returns empty
lists by default. Then add a rejection test per rule, asserting that `SaveChangesAsync` isn't called.

- [x] **Step 5: Commands and queries**

| Type | Input | Result |
|---|---|---|
| `ReplaceWorkingPeriodsCommand` | `DoctorId`, list of `(int DayOfWeek, string StartTime, string EndTime)` | `Unit` |
| `CreateTimeOffCommand` | `DoctorId`, `StartsAt`, `EndsAt`, `Reason` | `Guid` |
| `DeleteTimeOffCommand` | `DoctorId`, `Id` | `Unit` |
| `GetDoctorAvailabilityQuery` | `DoctorId`, `From`, `To` | `DoctorAvailabilityModel` |
| `GetAffectedAppointmentsQuery` | `DoctorId`, `StartsAt`, `EndsAt` | list of `AffectedAppointmentModel` |

```csharp
public record WorkingPeriodModel(int DayOfWeek, string StartTime, string EndTime);
public record TimeOffModel(Guid Id, string StartsAt, string EndsAt, string? Reason);
public record DoctorAvailabilityModel(
    IReadOnlyList<WorkingPeriodModel> WorkingPeriods, IReadOnlyList<TimeOffModel> TimeOff);
public record AffectedAppointmentModel(Guid Id, string PatientName, string StartsAt, int DurationMinutes);
```

- `DayOfWeek` is an `int` in the contract because the API's global `JsonStringEnumConverter` would
  serialize the enum as a name.
- Times are `HH:mm` strings, as in `ClinicSettingsModel`. Dates are formatted with
  `yyyy-MM-ddTHH:mm:ss` and the invariant culture.
- Every handler throws `NotFoundException` for an unknown doctor.
- Validators follow spec §5.5 and must report a malformed time as a validation error, not throw.
- Limit both query ranges to 366 days, with the start before the end.

- [x] **Step 6: Controller**

Add the five endpoints in spec §5.4. Class-level `[Authorize]`; `Admin,Staff` on everything except
the availability `GET`, which adds:

```csharp
if (User.FindFirstValue("role") == "Doctor"
    && User.FindFirstValue("doctorId") != doctorId.ToString())
    return Forbid();
```

- [x] **Step 7: Migration**

From `backend/src/CliniSys.Infrastructure`:

```bash
dotnet ef migrations add AddDoctorAvailability --startup-project ../CliniSys.Api
```

Check that it only creates the two tables with their indexes and foreign keys.

- [x] **Step 8: Verify**

Run from `backend/`. On a machine with only a newer .NET runtime, prefix with
`DOTNET_ROLL_FORWARD=Major`:

```bash
dotnet test
```

Then, against a local PostgreSQL:

- The migration applies to a database that already has doctors and appointments.
- A doctor with no schedule can be booked as before.
- Booking and rescheduling return 409 on a non-working day, across lunch and during time off.
- An appointment that starts before a time-off period and runs into it is listed as affected.
- A Doctor gets 200 for their own availability, and 403 for another doctor's and for every write.
- Replacing the week twice leaves only the second version.

- [x] **Step 9: Open the backend PR** ([#81](https://github.com/willianbrecher/clinisys/pull/81))

---

### Task 2: Frontend

**Branch:** `feature/68-doctor-availability-frontend`

**Files** (under `frontend/src`):
- Add: `api/doctorAvailability.ts`
- Add: `features/doctors/DoctorAvailabilityContent.tsx`, `features/doctors/availability.schema.ts`
- Add: `features/appointments/doctorAvailability.ts`
- Modify: `api/types.ts`, `App.tsx`, `features/doctors/DoctorsPage.tsx`
- Modify: `features/appointments/{AppointmentsPage,AppointmentFormContent}.tsx`, `appointment.schema.ts`
- Modify: `locales/{en-US,pt-BR,es-ES}/translation.json`

- [x] **Step 1: API layer**

Add the types matching Task 1's models and one function per endpoint.

- [x] **Step 2: Availability rules**

In `features/appointments/doctorAvailability.ts`, next to `clinicHours.ts`:

```ts
export type AvailabilityProblem = "not-working" | "time-off";

export function findAvailabilityProblem(
  startsAt: string, durationMinutes: number, availability: DoctorAvailabilityModel | null,
): AvailabilityProblem | null;
```

It mirrors `DoctorAvailabilityPolicy`, and returns `null` when availability hasn't loaded.

- [x] **Step 3: Availability screen**

- Add the `:id/availability` route under `doctors` in `App.tsx`, and an **Availability** button in
  both the table and the mobile cards.
- Use `max-w-2xl` with vertical scrolling for the dialog on this route; keep `max-w-sm` otherwise.
- Weekly schedule and time off save separately. Weekdays reuse the `settings.day_*` labels.
- For an all-day entry, send the last day's next midnight as the end, and show the last day when
  listing it. Build these strings from local date parts, never with `toISOString()`.
- Load time off from today to 366 days ahead, the maximum range the API accepts.
- Before creating time off, call the affected endpoint and show the confirmation from spec §6.1.
  Use the existing dialog component, not `window.confirm`.

- [x] **Step 4: Appointment form**

- Doctor to check: `appointment?.doctorId` when editing, otherwise the watched `doctorId`.
- Fetch availability for the selected date when the doctor or date changes. Use an `active` flag in
  the effect cleanup, as `DoctorFormContent` does, so an older response can't replace a newer one.
- Pass availability to `buildAppointmentSchema` and add a test for each problem.
- Once availability arrives, trigger validation of `startsAt` if it already has a value.
- Show that day's working hours under the date field.
- Use `state.defaultDoctorId` when creating. Keep the reset gated on `optionsLoaded` (#33).

- [x] **Step 5: Calendar**

- Add the doctor filter above the calendar for Admin and Staff. It also applies to the list view, and
  changing it returns the list to page 1.
- With one doctor in view, map working periods to `businessHours` entries. With no periods, keep the
  clinic's.
- Load availability in the `datesSet` callback for the visible range, and return time off as
  `display: "background"` events.
- Leave `hiddenDays`, `slotMinTime` and `slotMaxTime` based on clinic settings.
- `dateClick` ignores unavailable times and passes `defaultDoctorId`. A month-view click has no
  time, so only block it when the doctor doesn't work that weekday or is off all day.
- `eventClick` ignores background events, which have no `appointment`.

- [x] **Step 6: Locales**

Add the `availability` section to the three bundles, with identical keys.

- [x] **Step 7: Verify**

```bash
npm run lint
```

```bash
npm run build
```

With the browser set to a UTC-3 time zone:

- Set up a split shift and book inside it, across lunch and on a non-working day.
- Add partial, single-day and multi-day time off. Check the dates after reopening the screen.
- Add time off over an existing appointment: the warning lists it, and it stays booked.
- Switch doctors quickly in the form: hints and errors match the last one selected.
- Filter the calendar by doctor in month, week and day views; appointments line up with the shading.
- As a Doctor, the calendar shows their own schedule, with no filter or edit access.
- Watch the network panel on the calendar: no repeated requests while idle (#23).
- Check the three languages, and the availability screen at mobile width.

- [x] **Step 8: Open the frontend PR** ([#82](https://github.com/willianbrecher/clinisys/pull/82))

---

## Closing

- [x] Close #68 by hand after the three PRs merge.
- [x] Update the spec's status and this plan's checkboxes, and add any deviation to the spec.
