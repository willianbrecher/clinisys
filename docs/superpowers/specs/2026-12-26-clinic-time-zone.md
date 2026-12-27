# CliniSys — Clinic Time Zone Spec

Date: 2026-12-26
Status: Shipped — PRs [#75](https://github.com/willianbrecher/clinisys/pull/75), [#77](https://github.com/willianbrecher/clinisys/pull/77) and [#78](https://github.com/willianbrecher/clinisys/pull/78), all merged by 2026-12-27
Plan: [2026-12-26-clinic-time-zone.md](../plans/2026-12-26-clinic-time-zone.md)
Issue: [#74](https://github.com/willianbrecher/clinisys/issues/74)

## 1. Goal

Show appointments at the time they were booked for, and decide whether a time is in the past using
the clinic's clock instead of UTC.

## 2. Reproduction — confirmed

Reproduced on 2026-12-26 from `master` (`10135c2`), with a throwaway PostgreSQL, the API and the
frontend in a browser set to UTC-3.

| Symptom | Result |
|---|---|
| Display | Booked for 09:00, returned as `2026-12-28T09:00:00Z`. The calendar and list show 06:00; the edit form shows 09:00. |
| Booking | At 01:05 local time, bookings 60, 120 and 170 minutes ahead returned 400 "StartsAt must be in the future.". Bookings 190 and 240 minutes ahead returned 201. |
| Dashboard | With the browser clock simulated at 22:00 on 26 December, the page requested `date=2026-12-27` under a heading for the 26th, and showed the 27th's 09:00 appointment as 06:00. |

Rescheduling uses the same validation rule but wasn't tested separately.

## 3. Root cause

`Appointment.StartsAt` holds the clinic's wall-clock time. Npgsql requires `Kind=Utc`, so
`AppDbContext` applies that tag without converting the value. The tag then leaks out:

- `GetAppointmentsQueryHandler` returns the tagged value, which is serialized with a `Z`.
- `CreateAppointmentCommandValidator` and `RescheduleAppointmentCommandValidator` compare it with
  `DateTime.UtcNow`.

The dashboard has a separate mistake with the same effect: it takes today's date from
`toISOString()`, which is the UTC date.

## 4. Decisions

- **The storage convention stays.** Values remain wall-clock times tagged as UTC, so existing
  appointments need no conversion.
- **Default time zone:** `America/Sao_Paulo`, for new and existing installations. Chosen by the user
  on 2026-12-26. Clinics elsewhere must change it in Settings, which the release notes must say.
- **The clinic's time zone is authoritative in the backend only.** The frontend keeps using the
  browser's clock for its own checks. The two differ only for someone working from another time
  zone, and the backend then has the final word.

## 5. Design

### 5.1 Display fix

In `GetAppointmentsQueryHandler`, return `StartsAt` with its tag removed:

```csharp
DateTime.SpecifyKind(a.StartsAt, DateTimeKind.Unspecified)
```

It is then serialized without a `Z`, and `new Date()` reads it as local time. The list, calendar,
dashboard and edit form need no change. `CreatedAt` is a real UTC instant and keeps its `Z`.

### 5.2 Dashboard date

In `DashboardPage.tsx`, build the date from local parts. `AppointmentsPage.tsx` already does this
for `todayStr`, so move that code to a shared `toLocalDateString(date)` in `lib/` and use it in both.

### 5.3 Clinic time zone setting

- `ClinicSettings` gains `TimeZoneId`, an IANA identifier, defaulting to `America/Sao_Paulo` in the
  entity.
- Migration `AddClinicTimeZone` adds the required column with the same default, which fills the
  existing row.
- `ClinicSettingsModel` returns `timeZoneId`.
- In the update request and command, `timeZoneId` is optional, and omitting it keeps the current
  value. A frontend that doesn't know the field yet can still save settings.
- The validator accepts only IDs that `TimeZoneInfo.TryFindSystemTimeZoneById` resolves and that
  have `HasIanaId` set, so Windows names are rejected.
- **`backend/Dockerfile` must install `tzdata`.** The Alpine runtime image has no time zone data,
  confirmed in the current API image. Without it, every lookup would fail in production while
  working in development.

### 5.4 Clinic clock

Add `IClinicClock` to the Application layer:

```csharp
public interface IClinicClock
{
    Task<DateTime> GetLocalNowAsync(CancellationToken ct = default);
}
```

The implementation reads `TimeZoneId` from `IClinicSettingsRepository` and converts the current time
from an injected `TimeProvider`. The result has `Kind=Unspecified`.

Both appointment validators receive the clock and replace the `DateTime.UtcNow` rule with a
`MustAsync` one. The message and the 400 status don't change. `ValidationBehaviour` already calls
`ValidateAsync`, so it needs no change.

### 5.5 Settings screen

`SettingsPage.tsx` gains a time zone `<select>` under the opening hours, listing
`Intl.supportedValuesOf("timeZone")`. Always include `UTC` and the saved value, since browsers may
leave them out of that list. The TypeScript `lib` setting needs `ES2022.Intl` for this function.

Add the label to the three locale bundles.

## 6. Tests

NUnit:

- **Query handler:** `StartsAt` is returned with `Kind=Unspecified` and the same clock time;
  `CreatedAt` is unchanged.
- **Clock:** zones behind UTC, ahead of UTC and at UTC; a case where the local date differs from the
  UTC date; both sides of a daylight saving change.
- **Appointment validators:** one minute before, exactly at and one minute after the clinic's
  current time. The existing tests must switch to `TestValidateAsync`.
- **Settings:** valid ID, unknown ID and Windows ID; an omitted ID keeps the current value.

Manual, repeating §2 in a UTC-3 browser:

- The calendar, list, dashboard and form all show the booked time.
- Booking and rescheduling to one hour ahead succeed, and to a past time fail.
- The dashboard shows the current day after 21:00.
- **Run the API from its Docker image** to cover the `tzdata` change.
- An existing database gets `America/Sao_Paulo` after the migration.

## 7. Delivery

| Order | PR | Content |
|---|---|---|
| 1 | Docs | This spec and its plan |
| 2 | Backend: display | §5.1. Small, no migration, and unblocks the calendar work in #68 |
| 3 | Backend: time zone | §5.3 and §5.4, including the Dockerfile |
| 4 | Frontend | §5.2 and §5.5, after PR 3 |

All use `Refs #74`. Close the issue by hand once they have merged.

## 8. Non-goals

- Storing appointments as real UTC instants.
- A time zone per user or per doctor.
- Using the clinic's time zone for the frontend's own checks.
- The patient birth-date validators, which also use `DateTime.UtcNow`. The effect is limited to
  births registered on the same day.

## 9. Separate bug found while reproducing

On first load, the calendar can miss weekend appointments when the clinic opens on weekends. With
all seven days open, it requested only 28 December to 2 January, and the appointment on Sunday the
27th was missing until the user moved to another week and back.

The likely cause is that the calendar renders with the default Monday-to-Friday days before the
clinic settings arrive, and doesn't request the events again afterwards. It isn't related to time
zones and needs its own issue.
