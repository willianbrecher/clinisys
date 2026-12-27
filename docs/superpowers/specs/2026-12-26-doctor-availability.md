# CliniSys — Per-Doctor Availability and Time Off Spec

Date: 2026-12-26
Status: Shipped — PRs [#80](https://github.com/willianbrecher/clinisys/pull/80) (docs), [#81](https://github.com/willianbrecher/clinisys/pull/81) (backend) and [#82](https://github.com/willianbrecher/clinisys/pull/82) (frontend), all merged by 2026-12-27
Plan: [2026-12-26-doctor-availability.md](../plans/2026-12-26-doctor-availability.md)
Issue: [#68](https://github.com/willianbrecher/clinisys/issues/68)

## 1. Goal

Give each doctor a weekly working schedule and time off, and reject appointments outside them.
Today any doctor can be booked at any time the clinic is open.

## 2. Decisions

Answered by the user on 2026-12-26:

| Question | Decision |
|---|---|
| Who edits schedules and time off? | Admin and Staff. Doctors can only view their own. |
| Time off over existing appointments? | Warn with the list of affected appointments, then allow. Appointments stay booked. |
| Squeeze-ins outside availability? | Not in this version; always rejected. |

## 3. Current state — confirmed

- `Doctor` holds only `Id`, `UserId`, `Specialty` and `IsActive`.
- `CreateAppointmentCommandHandler` checks clinic open hours and overlap in two private methods.
  `RescheduleAppointmentCommandHandler` repeats both checks inline.
- `Appointment.StartsAt` is documented as UTC but holds the clinic's **wall-clock time**.
  `AppDbContext` stamps `Kind=Utc` without shifting the value, and the frontend sends and queries
  naive local strings.
- `ClinicSettings.OpenDays` numbers weekdays 0=Sunday to 6=Saturday, matching both .NET's
  `DayOfWeek` and FullCalendar.
- `/doctors` in the frontend is restricted to Admin and Staff. The Doctor role only sees the
  appointments calendar.
- The calendar has no doctor filter: Admin and Staff always see every doctor's appointments.
- Conflict messages are hardcoded in English. `IMessageLocalizer` is registered but not used by
  any handler.

## 4. Rules

1. **No schedule configured:** the doctor follows clinic hours, as today. Existing doctors need no
   data migration. Time off still applies.
2. **Schedule configured:** the whole appointment must fit inside one working period. A weekday
   without periods is a day the doctor doesn't work.
3. **Clinic hours always apply as well.** If the clinic shortens its hours later, the shorter
   window wins without editing each doctor.
4. **Time off** blocks any appointment that overlaps it, even partly. Its end is exclusive, so time
   off ending at 14:00 allows an appointment at 14:00.
5. **Create and reschedule** both enforce these rules. Status changes don't, so an appointment left
   inside time off can still be completed or cancelled.
6. **Existing appointments are never changed** by editing a schedule or adding time off.

## 5. Backend design

### 5.1 Entities

```csharp
public class DoctorWorkingPeriod
{
    public Guid Id { get; set; }
    public Guid DoctorId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

public class DoctorTimeOff
{
    public Guid Id { get; set; }
    public Guid DoctorId { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string? Reason { get; set; }
}
```

- Both have a cascading FK to `Doctor`, since they mean nothing without it. Index
  `DoctorWorkingPeriod` on `DoctorId` and `DoctorTimeOff` on `(DoctorId, StartsAt)`.
- `DoctorTimeOff` times are wall-clock, like `Appointment.StartsAt`, and need the same `utcKind`
  converter in `AppDbContext`.
- A full day off is stored as midnight to the next midnight, so there is no separate all-day flag.
- Migration: `AddDoctorAvailability`. It creates two tables and changes no existing ones.

### 5.2 Shared scheduling check

Add `Application/Common/Scheduling/DoctorAvailabilityPolicy`, a static class with no dependencies:

```csharp
public static void EnsureAvailable(
    DateTime startsAt, int durationMinutes,
    IReadOnlyCollection<DoctorWorkingPeriod> periods,
    IReadOnlyCollection<DoctorTimeOff> timeOff);
```

Both appointment handlers call it after the clinic-hours check and before the overlap check. It
throws `ConflictException`:

- `"The doctor does not work at that time."`
- `"The doctor is on time off at that time."`

End times are compared as `DateTime`, not with `TimeOnly.AddMinutes`, which wraps at midnight (#62).
The duplicated clinic-hours and overlap code stays as it is.

### 5.3 Repository

`IDoctorAvailabilityRepository`:

- `GetWorkingPeriodsAsync(doctorId)`
- `ReplaceWorkingPeriodsAsync(doctorId, periods)`
- `GetTimeOffAsync(doctorId, from, to)` — entries overlapping the range
- `GetTimeOffByIdAsync(doctorId, id)`, `AddTimeOffAsync`, `RemoveTimeOff`
- `SaveChangesAsync`

`IAppointmentRepository` gains `GetActiveByDoctorInRangeAsync(doctorId, from, to)`. It returns
`Scheduled` and `Confirmed` appointments overlapping the range, with the patient loaded.

### 5.4 Endpoints

New `DoctorAvailabilityController`, under `api/doctors/{doctorId}/availability`:

| Method and path | Roles | Behavior |
|---|---|---|
| `GET ?from&to` | Admin, Staff, own Doctor | Working periods, plus time off overlapping the range |
| `PUT /working-periods` | Admin, Staff | Replaces the whole week; an empty list returns to clinic hours |
| `GET /time-off/affected?startsAt&endsAt` | Admin, Staff | Active appointments that the time off would overlap |
| `POST /time-off` | Admin, Staff | Creates the entry, returns 201 |
| `DELETE /time-off/{id}` | Admin, Staff | Deletes the entry, returns 204 |

- A Doctor requesting another doctor's availability gets 403. The controller compares the route ID
  with the `doctorId` claim.
- An unknown doctor returns 404. A time-off ID belonging to another doctor also returns 404.
- The warning is a separate read, so `POST` doesn't enforce it. An appointment booked between the
  warning and the save stays booked, which matches rule 6.
- Time off is corrected by deleting and recreating it; there is no update endpoint.
- Weekdays are returned as numbers, times as `HH:mm`, and dates as `yyyy-MM-ddTHH:mm:ss` without an
  offset, so the browser never shifts them.

### 5.5 Validation

Working periods:

- `StartTime` is before `EndTime`, and the weekday is valid.
- Periods on the same day don't overlap or touch. Touching periods (08:00–12:00 and 12:00–18:00)
  should be a single one, otherwise rule 2 would reject an appointment across noon.
- Periods outside the clinic's current hours are accepted, because rule 3 already limits them.

Time off:

- `StartsAt` is before `EndsAt`, with a maximum length of 366 days.
- `Reason` is optional, up to 200 characters.
- Past dates are accepted, so the comparison with `DateTime.UtcNow` described in §8 isn't repeated.

## 6. Frontend design

### 6.1 Editing availability

- New nested route `/doctors/:id/availability`, opened from an **Availability** button in the
  doctors list, for Admin and Staff.
- **Weekly schedule:** one row per weekday with its periods, and controls to add or remove them. A
  notice says the doctor follows clinic hours while nothing is configured.
- **Time off:** current and future entries, with delete. The form takes a start, an end, an
  "all day" option and a reason.
- Saving time off first calls `/time-off/affected`. If anything is returned, a confirmation lists
  each patient and time and states that the appointments will stay booked.
- The doctors dialog is `max-w-sm`, too narrow for this form, and needs a wider size on this route.

### 6.2 Appointment form

- When a doctor is selected, load their availability for the chosen date and show that day's
  working hours under the date field.
- Add a schema check mirroring `DoctorAvailabilityPolicy`, next to the existing `open-hours` one.
- Revalidate the date when the doctor or their availability changes, and ignore responses for a
  previously selected doctor.
- If availability can't be loaded, allow submission and rely on the backend, as with clinic
  settings today.

### 6.3 Calendar

- Add a doctor filter for Admin and Staff, defaulting to all doctors. The Doctor role always uses
  their own ID.
- With one doctor in view, `businessHours` uses their working periods, and time off appears as
  background events. With all doctors, the calendar looks as it does today.
- Clicking an unavailable time does nothing, like the existing closed-hours guard.
- Clicking an available time opens the form with the filtered doctor already selected.
- Keep the event callbacks memoized. An unstable callback caused the fetch loop in #23.

### 6.4 Locales

Add an `availability` section to `en-US`, `pt-BR` and `es-ES`. Backend conflict messages stay in
English, following the current pattern.

## 7. Tests

NUnit, in `CliniSys.Application.Tests`:

- **Policy:** no schedule; inside a period; exact start and end boundaries; spanning a lunch break;
  non-working weekday; time off touching, partly overlapping and containing the appointment;
  appointment running past midnight.
- **Create and reschedule handlers:** both reject unavailable times and save nothing. Existing tests
  still pass with no schedule configured.
- **Validators:** inverted, overlapping and touching periods; time-off limits.
- **Handlers:** replacing a week, clearing it, and deleting another doctor's time off.

The frontend has no test runner, so its behavior is checked manually, together with the 403 for
another doctor's availability and the date-range queries.

## 8. Prerequisite: clinic time zone bugs

Two existing problems come from storing wall-clock time tagged as UTC. Both were reproduced
on 2026-12-26 and are covered by the [clinic time zone spec](2026-12-26-clinic-time-zone.md)
([#74](https://github.com/willianbrecher/clinisys/issues/74)):

- **Booking:** both appointment validators compare the wall-clock `StartsAt` with
  `DateTime.UtcNow`. In a UTC-3 clinic, appointments for the next three hours are rejected.
- **Display:** `AppointmentModel.StartsAt` has `Kind=Utc`, so it is serialized with a `Z`. The list,
  calendar and dashboard pass it to `new Date()`, which shifts it to the browser's time zone. An
  appointment typed as 09:00 appears at 06:00 in a UTC-3 browser.

The display problem must be fixed before the calendar work in §6.3. Otherwise appointments would
appear three hours away from the working hours they belong to.

## 9. Non-goals

- Squeeze-ins or any availability override.
- Doctors editing their own schedule.
- Recurring time off, alternating weeks or a schedule with start and end dates.
- Clinic-wide holidays.
- Rescheduling or notifying patients affected by time off.
- A warning when a new weekly schedule leaves existing appointments outside it. They stay booked.
- Preventing two simultaneous requests from booking the same slot, a gap that already exists.

## 10. Delivery

| PR | Content |
|---|---|
| Docs | This spec and its plan |
| Backend | Entities, migration, policy, endpoints and tests |
| Frontend | Availability screen, appointment form and calendar |

All use `Refs #68`. The backend PR lands before the frontend one.

## 11. Differences from the plan

- **Calendar (§6.3):** availability is loaded together with the calendar's events instead of in
  `datesSet`, so both always cover the same range.
- **Appointment form (§6.2):** the date is also revalidated when the time or duration changes, so an
  unavailable time is flagged before saving.
- **Availability screen (§6.1):** split into two components, one for the schedule and one for time off.
