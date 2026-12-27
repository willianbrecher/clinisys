# Clinic Time Zone Implementation Plan

> Implement task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. Tasks 1 and 2 are
> independent of each other. **Merge Task 2's PR before Task 3's.**

**Goal:** Show appointments at the time they were booked for, and check for past times using the
clinic's clock (#74).
Spec: `docs/superpowers/specs/2026-12-26-clinic-time-zone.md`.

**Tech Stack:** .NET 8/C# 12, EF Core and NUnit (Tasks 1 and 2); React 18 and TypeScript (Task 3).

## Global Constraints

- Four PRs, all `Refs #74`, assignee `willianbrecher`. Label `bug` on the code PRs and
  `documentation` on the docs PR. Close #74 by hand once all have merged.
- Never convert stored appointment times. Only the current time is converted.
- Backend tests run from `backend/` with `dotnet test`. On a machine with only a newer .NET runtime,
  prefix with `DOTNET_ROLL_FORWARD=Major`.

---

### Task 0: Docs PR

**Branch:** `fix/74-clinic-time-zone-spec`, from `master`

- [x] Commit this plan and its spec only. The #68 documents belong to their own branch.

---

### Task 1: Display fix (backend)

**Branch:** `fix/74-appointment-display-time`

**Files:**
- Modify: `backend/src/CliniSys.Application/Queries/Appointments/GetAppointments/GetAppointmentsQueryHandler.cs`
- Add: `backend/test/CliniSys.Application.Tests/Appointments/GetAppointmentsQueryHandlerTests.cs`

- [x] **Step 1: Failing test**

Stub `GetPagedAsync` with an appointment whose `StartsAt` has `Kind=Utc`, with its patient, doctor
and user filled in. Assert the returned kind explicitly, because `DateTime` equality ignores it:

```csharp
item.StartsAt.Should().Be(Builders.FutureStart);
item.StartsAt.Kind.Should().Be(DateTimeKind.Unspecified);
item.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
```

- [x] **Step 2: Fix the mapping**

```csharp
// Stored wall-clock times are tagged Utc for Npgsql; keeping the tag would serialize a "Z" and
// make browsers shift the time.
DateTime.SpecifyKind(a.StartsAt, DateTimeKind.Unspecified), a.DurationMinutes, a.Status, a.Notes, a.CreatedAt
```

- [x] **Step 3: Verify**

Run the tests. Then, in a UTC-3 browser, book 09:00 and check that the calendar, list, dashboard and
edit form all show 09:00.

- [x] **Step 4: Open the PR** ([#75](https://github.com/willianbrecher/clinisys/pull/75)). Merging it unblocks the frontend work in #68.

---

### Task 2: Time zone setting and clinic clock (backend)

**Branch:** `fix/74-clinic-time-zone-backend`

**Files** (under `backend/src` unless noted):
- Modify: `CliniSys.Domain/Entities/ClinicSettings.cs`, `CliniSys.Infrastructure/Persistence/AppDbContext.cs`
- Add: migration `AddClinicTimeZone` (generated)
- Modify: `UpdateClinicSettingsCommand.cs`, its handler and validator
- Modify: `GetClinicSettingsQueryHandler.cs`, `UpdateClinicSettingsRequest.cs`, `ClinicSettingsController.cs`
- Add: `CliniSys.Application/Common/Interfaces/IClinicClock.cs`
- Add: `CliniSys.Application/Common/Scheduling/ClinicClock.cs`
- Modify: `CliniSys.Application/DependencyInjection.cs`
- Modify: `CreateAppointmentCommandValidator.cs`, `RescheduleAppointmentCommandValidator.cs`
- Modify: `backend/Dockerfile`
- Tests: `backend/test/CliniSys.Application.Tests/{Scheduling,ClinicSettings,Appointments}/`

- [x] **Step 1: Setting and migration**

Add to `ClinicSettings`:

```csharp
/// <summary>IANA time zone the clinic operates in.</summary>
public string TimeZoneId { get; set; } = "America/Sao_Paulo";
```

Configure it in `AppDbContext` so the migration fills the existing row:

```csharp
e.Property(s => s.TimeZoneId).HasMaxLength(100).HasDefaultValue("America/Sao_Paulo");
```

From `backend/src/CliniSys.Infrastructure`:

```bash
dotnet ef migrations add AddClinicTimeZone --startup-project ../CliniSys.Api
```

Check that the migration only adds this column, as required and with the default.

- [x] **Step 2: Read and update the setting**

- Add `TimeZoneId` to `ClinicSettingsModel`.
- Add a trailing `string? TimeZoneId = null` to the request and the command, and pass it through the
  controller.
- In the handler, only assign it when it isn't null.
- Validate it, with tests for the cases in spec §6:

```csharp
RuleFor(x => x.TimeZoneId)
    .Must(id => TimeZoneInfo.TryFindSystemTimeZoneById(id!, out var zone) && zone.HasIanaId)
    .When(x => x.TimeZoneId is not null)
    .WithMessage("TimeZoneId must be a valid IANA time zone.");
```

- [x] **Step 3: Clinic clock, tests first**

```csharp
public class ClinicClock : IClinicClock
{
    private readonly IClinicSettingsRepository _settings;
    private readonly TimeProvider _time;

    public ClinicClock(IClinicSettingsRepository settings, TimeProvider time)
    {
        _settings = settings; _time = time;
    }

    public async Task<DateTime> GetLocalNowAsync(CancellationToken ct = default)
    {
        var clinic = await _settings.GetSingletonAsync(ct);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(clinic.TimeZoneId);
        return TimeZoneInfo.ConvertTime(_time.GetUtcNow(), zone).DateTime;
    }
}
```

- Register `TimeProvider.System` as a singleton and `IClinicClock` as scoped.
- In the tests, use a small `TimeProvider` subclass returning a fixed `GetUtcNow()`; no new package
  is needed. Use `America/New_York` for the daylight saving cases, since Brazil no longer has it.

- [x] **Step 4: Appointment validators**

Inject `IClinicClock` into both and replace the `StartsAt` rule:

```csharp
RuleFor(x => x.StartsAt)
    .MustAsync(async (startsAt, ct) => startsAt > await clock.GetLocalNowAsync(ct))
    .WithMessage("StartsAt must be in the future.");
```

Convert both test fixtures to `TestValidateAsync` with a substitute clock at a fixed time, and test
the boundaries from spec §6. A synchronous `TestValidate` throws once a validator has an async rule.

- [x] **Step 5: Docker image**

In the runtime stage of `backend/Dockerfile`:

```dockerfile
RUN apk add --no-cache icu-libs tzdata
```

- [x] **Step 6: Verify**

- `dotnet test` passes.
- The migration applies to a database that already has a settings row, which then has
  `America/Sao_Paulo`.
- **With the API running from its Docker image:** saving settings with a valid time zone succeeds,
  and one with an unknown ID returns 400.
- With the clinic in `America/Sao_Paulo`, booking and rescheduling one hour ahead succeed, and one
  minute in the past fails with 400.
- After changing the clinic to `UTC`, the same one-hour-ahead booking is rejected.
- Saving settings without `timeZoneId`, as the current frontend does, keeps the stored value.

- [x] **Step 7: Open the PR** ([#77](https://github.com/willianbrecher/clinisys/pull/77))

State in the body that clinics outside `America/Sao_Paulo` must change their time zone after
updating. Until Task 3 ships, that is only possible through the API.

---

### Task 3: Settings field and dashboard date (frontend)

**Branch:** `fix/74-clinic-time-zone-frontend`

**Files** (under `frontend`):
- Add: `src/lib/date.ts`
- Modify: `src/features/dashboard/DashboardPage.tsx`, `src/features/appointments/AppointmentsPage.tsx`
- Modify: `src/features/settings/{SettingsPage.tsx,settings.schema.ts}`
- Modify: `src/api/{types,clinicSettings}.ts`, `tsconfig.app.json`
- Modify: `src/locales/{en-US,pt-BR,es-ES}/translation.json`

- [x] **Step 1: Local date helper**

```ts
export function toLocalDateString(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}
```

Use it for `today` in `DashboardPage` and `todayStr` in `AppointmentsPage`, removing the `pad` and
`now` left unused there.

- [x] **Step 2: Time zone field**

- Add `timeZoneId` to `ClinicSettingsModel`, the update call, the schema and the form's `reset`.
- Add `"ES2022.Intl"` to `lib` in `tsconfig.app.json`.
- Build the options from `Intl.supportedValuesOf("timeZone")` plus `UTC` and the saved value, without
  duplicates and sorted.
- Use a native `<select>` with the classes the appointment form uses. Keep the saved value in the
  options before calling `reset`, or the field opens blank, as happened in #33 and #49.
- Add `settings.timeZone` to the three bundles: "Time Zone", "Fuso Horário" and "Zona horaria".

- [x] **Step 3: Verify**

```bash
npm run lint
```

```bash
npm run build
```

- The field opens on the saved value, and a change survives a reload.
- With the browser clock simulated at 22:00, the dashboard requests the current day.
- The calendar still blocks past days.
- The label is correct in the three languages.

- [x] **Step 4: Open the PR** ([#78](https://github.com/willianbrecher/clinisys/pull/78))

---

## Closing

- [x] Repeat the reproduction in spec §2 with everything merged.
- [x] Close #74 by hand.
- [x] Update the spec's status, these checkboxes, the prerequisite in the #68 plan, and the settings
  description in `README.md`.

## Deviations

- **Time zone field (Task 3, Step 2):** kept in component state, like the open days, instead of the
  form schema and `reset`. The saved value is then always among the options, so the field can't open
  blank.
