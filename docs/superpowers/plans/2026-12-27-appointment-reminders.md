# Appointment Reminders Implementation Plan

> Implement task-by-task, in order. Steps use checkbox (`- [ ]`) syntax for tracking. **Merge each
> task's PR before starting the next** — Tasks 2 and 4 use what the previous ones add.

**Goal:** Email patients before their appointments and show staff the result (#70).
Spec: `docs/superpowers/specs/2026-12-27-appointment-reminders.md`.

**Tech Stack:** .NET 8/C# 12, EF Core, MailKit and NUnit (Tasks 1 and 2); Docker Compose and Mailpit
(Task 3); React 18, TypeScript and Yup (Task 4).

## Global Constraints

- Five PRs, all `Refs #70`. Close #70 by hand once all have merged.
- Label `enhancement` for code and configuration and `documentation` for docs, assignee
  `willianbrecher`.
- XML doc comments on public backend types, as in the surrounding code. No other comments unless
  they explain a non-obvious WHY.
- **Tests and manual checks never use a real mail server or a real address.** Use Mailpit and
  `@example.com`.

## Prerequisite

- [x] **Patients can be saved without an email.** The patient form sent an empty string, which the API
  rejected, so staff couldn't leave the email blank or remove it
  ([#90](https://github.com/willianbrecher/clinisys/issues/90)). The fix stores a blank email as null and
  changes the same patient handlers as Task 1, so merge it before starting that task.

---

### Task 0: Docs PR

**Branch:** `feature/70-appointment-reminders-spec`

- [x] Commit the spec and this plan, then open the PR with label `documentation`.

---

### Task 1: Clinic details, settings and patient opt-out (backend)

**Branch:** `feature/70-reminder-settings-backend`

**Files** (under `backend/src` unless noted):
- Modify: `CliniSys.Domain/Entities/{ClinicSettings,Patient,Appointment}.cs`, `AppDbContext.cs`
- Modify: `UpdateClinicSettings` command, validator, handler and request; `ClinicSettingsController.cs`;
  `GetClinicSettingsQueryHandler.cs`
- Modify: `CreatePatient` and `UpdatePatient` commands, handlers and requests; `PatientsController.cs`;
  `GetPatientsQueryHandler.cs`, `GetPatientByIdQueryHandler.cs`
- Modify: the create and reschedule appointment handlers
- Add: `CliniSys.Application/Common/Interfaces/IEmailSender.cs`
- Add: `CliniSys.Infrastructure/Email/{EmailOptions,SmtpEmailSender}.cs`
- Modify: `DependencyInjection.cs`, and `CliniSys.Api/appsettings.Development.json` to use Mailpit
- Add: migration `AddReminderSettings` (generated)
- Tests: `backend/test/CliniSys.Application.Tests/{ClinicSettings,Patients,Appointments}/`

- [x] **Step 1: Entities and migration**

Add the fields in spec §4.1, except `AppointmentReminder`. Every new column is required, so set the
defaults for existing rows with `HasDefaultValue` where the CLR default is wrong: hours 24, language
`pt-BR` and `ReceivesReminders` true. For `ReceivesReminders`, also set the sentinel to true, or EF Core
treats an explicit false as "not set" and stores true.

`ScheduledAt` uses the same `utcKind` converter as `CreatedAt`. Edit the generated migration to fill it:

```csharp
migrationBuilder.Sql("""UPDATE "Appointments" SET "ScheduledAt" = "CreatedAt";""");
```

- [x] **Step 2: `ScheduledAt`, tests first**

Create sets it from `TimeProvider`. Reschedule sets it only when `StartsAt` changes. Compare before
assigning, by value: `DateTime` equality ignores `Kind`, which is what is needed here.

- [x] **Step 3: Email sender**

```csharp
public interface IEmailSender
{
    bool IsConfigured { get; }
    Task<EmailResult> SendAsync(EmailMessage message, CancellationToken ct = default);
}

public record EmailMessage(string FromName, string ToName, string ToAddress, string Subject, string Body);

public record EmailResult(EmailOutcome Outcome, int? StatusCode = null);

public enum EmailOutcome { Accepted, TemporaryFailure, Rejected, Interrupted }
```

It returns a result instead of throwing, so Application doesn't depend on MailKit. The sender maps:

| Where it fails | Outcome |
|---|---|
| Connecting, or signing in | `TemporaryFailure` |
| `SendAsync` throws `SmtpCommandException` | `TemporaryFailure` for 4xx, `Rejected` for 5xx |
| `SendAsync` throws anything else, including a timeout | `Interrupted` |
| The address can't be parsed | `Rejected` |
| Disconnecting, after the message was accepted | `Accepted` |

- `EmailOptions` binds the `Email` section. An empty string counts as not set, because Compose passes
  empty variables through.
- Fail at startup when `Email__Security` isn't one of the three values, instead of falling back to an
  unencrypted connection. With `StartTls`, use `SecureSocketOptions.StartTls`, not
  `StartTlsWhenAvailable`, for the same reason.
- Don't attach MailKit's `ProtocolLogger`, which records the conversation with the server.

- [x] **Step 4: Settings, tests first**

Extend the command, request and model as in spec §4.6. New values are nullable, and null keeps the
current one. The validator limits lengths, rejects line breaks in the name, address and phone, and
checks the hours and the language. The handler works out the final values and, **only when they leave
reminders on**, throws `ConflictException` if the name is empty.

Check `IEmailSender.IsConfigured` only when reminders go from off to on. Otherwise, a mail server
removed later would stop Admin from saving the opening hours.

- [x] **Step 5: Patients, tests first**

Add `bool? ReceivesReminders = null` to both commands and requests, and `ReceivesReminders` to
`PatientModel`.

- [x] **Step 6: Verify**

Run `dotnet test`. Then, against a local PostgreSQL that already has data:

- The migration keeps existing rows. Patients receive reminders, and `ScheduledAt` equals `CreatedAt`.
- Creating a patient with `receivesReminders: false` stores false.
- `ScheduledAt` changes with the start time and stays the same for notes, duration or type.
- Requests without the new fields, as the current frontend sends them, change none of them.
- Turning reminders on fails with 409 without a name, and without a mail server.
- `GET /api/clinic-settings` doesn't reveal the mail configuration.

- [x] **Step 7: Open the PR**

---

### Task 2: Sending reminders (backend)

**Branch:** `feature/70-reminder-sending-backend`

**Files** (under `backend/src` unless noted):
- Add: `CliniSys.Domain/Entities/AppointmentReminder.cs`, `Enums/{ReminderStatus,ReminderReason}.cs`
- Add: `CliniSys.Application/Common/Interfaces/Repositories/IAppointmentReminderRepository.cs`
- Add: `CliniSys.Application/Common/Reminders/ReminderMessageBuilder.cs`
- Add: `CliniSys.Application/Commands/Reminders/SendDueReminders/`
- Add: `CliniSys.Infrastructure/Persistence/Repositories/AppointmentReminderRepository.cs`
- Add: `CliniSys.Infrastructure/Reminders/ReminderWorker.cs`
- Add: migration `AddAppointmentReminders` (generated)
- Modify: `AppDbContext.cs`, `DependencyInjection.cs`, `Locales/*.json`
- Modify: `GetAppointmentsQueryHandler.cs`, `AppointmentRepository.cs`
- Tests: `backend/test/CliniSys.Application.Tests/Reminders/`

- [x] **Step 1: Entity and repository**

Add the entity with the unique index on `AppointmentId` and `ScheduledAt`, and cascade delete from the
appointment. Store both enums as text, so new values don't depend on their order.

```csharp
Task<int> FailInterruptedAsync(DateTime startedBefore, DateTime utcNow, CancellationToken ct = default);
Task<List<DueReminder>> GetDueAsync(
    DateTime clinicNow, int hoursBefore, DateTime utcNow, int limit, CancellationToken ct = default);
Task<Appointment?> GetAppointmentAsync(Guid appointmentId, CancellationToken ct = default);
Task<bool> TryAddAsync(AppointmentReminder reminder, CancellationToken ct = default);
Task<bool> TryStartRetryAsync(ReminderRetry retry, DateTime utcNow, CancellationToken ct = default);
Task<bool> TryCloseRetryAsync(
    ReminderRetry retry, ReminderReason? skipReason, DateTime utcNow, CancellationToken ct = default);
Task FinishAsync(
    Guid reminderId, ReminderStatus status, ReminderReason? reason, DateTime utcNow, CancellationToken ct = default);
Task<IReadOnlyDictionary<Guid, AppointmentReminder>> GetCurrentAsync(
    IReadOnlyCollection<Guid> appointmentIds, CancellationToken ct = default);
```

- `TryAddAsync` returns false on a unique violation (`PostgresException.SqlState` 23505) and detaches
  the entity, or every later save in the same pass would fail.
- `DueReminder` carries the appointment and, for a retry, a `ReminderRetry` with the reminder as read.
- `TryStartRetryAsync` and `TryCloseRetryAsync` are each an `ExecuteUpdateAsync` filtered by `Retrying`
  and the expected attempts, so only one instance gets it.
- `GetAppointmentAsync` reads without tracking, with the patient and doctor, just before each send.
  The worker must never save an appointment.
- Compare `StartsAt <= clinicNow + hours`, with the arithmetic outside the column so an index can be
  used. Tag `clinicNow` as UTC before querying, because Npgsql rejects other kinds for this column.

- [x] **Step 2: Message, tests first**

`ReminderMessageBuilder` returns the subject and body from the clinic, appointment and language. Add a
`reminder` section to the three `Locales` files and load the chosen language explicitly, without
changing `CultureInfo.CurrentUICulture`. Share the file loading with `MessageLocalizer`. Format the date
and time with the clinic language's `CultureInfo`.

Insert values without treating them as format strings: a clinic name may contain `{0}`.

- [x] **Step 3: Processing, tests first**

`SendDueRemindersCommandHandler` follows spec §4.2 and §4.3, using `IClinicClock` and `TimeProvider`.
Keep the order: check the appointment again, claim, send, save the result. Once a message was sent,
save its result with `CancellationToken.None`, so a shutdown doesn't leave it unrecorded.

Each reminder has its own `try`. If saving a result fails, log it and leave the row in `Sending`; it is
marked as interrupted later and never sent again.

- [x] **Step 4: Worker**

```csharp
protected override async Task ExecuteAsync(CancellationToken stoppingToken)
{
    using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
    do
    {
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ISender>()
                .Send(new SendDueRemindersCommand(), stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Checking due reminders failed.");
        }
    } while (await timer.WaitForNextTickAsync(stoppingToken));
}
```

Hosted services start in `app.Run()`, after the migrations. Check that EF Core's sensitive data logging
stays off, because its errors could include patient data.

- [x] **Step 5: Show the result**

Add the reminder for the current `ScheduledAt` to the appointments query and the three fields to
`AppointmentModel`. Load them with one extra query per page of results, not one per appointment.

- [x] **Step 6: Verify**

Run `dotnet test`. Then, against PostgreSQL and a throwaway Mailpit container:

- A due reminder arrives once, with the right text in the three languages.
- It doesn't arrive again after more passes, an API restart, or with two APIs on the same database.
- Killing the API during a send leaves the reminder as interrupted, and it isn't sent again. Use a fake
  server that accepts the connection and never answers.
- With the server down, it is retried and arrives when the server is back.
- A 4xx and a 5xx answer give a retry and a final failure.
- Each skip reason, cancelled appointments, and an appointment moved away and back.
- A status change made during a send keeps both the status and the reminder's result.
- A clinic in `Asia/Tokyo` and one in `America/Sao_Paulo` get the right due times.
- The logs of all of the above contain no patient name, address, or mail password.

- [x] **Step 7: Open the PR**

---

### Task 3: Configuration

**Branch:** `feature/70-reminder-configuration`

**Files:** `docker-compose.dev.yml`, `docker-compose.yml`, `.env.example`, `README.md`

- [x] Add `axllent/mailpit` to `docker-compose.dev.yml`, pinned to a version, with ports
  `127.0.0.1:1025:1025` and `127.0.0.1:8025:8025`.
- [x] Pass the `Email__*` variables in `docker-compose.yml` from `EMAIL_*` in `.env`, empty by default.
  Document them in `.env.example`.
- [x] Explain in the README how to turn reminders on, which variables are needed and how to use
  Mailpit.
- [x] Verify that the full Compose stack starts without any `EMAIL_*` variable, and that reminders
  arrive in Mailpit when they are set. Then open the PR.

---

### Task 4: Frontend

**Branch:** `feature/70-reminders-frontend`

**Files** (under `frontend/src`):
- Modify: `api/{types,clinicSettings,patients}.ts`
- Modify: `features/settings/{SettingsPage.tsx,settings.schema.ts}`
- Modify: `features/patients/{PatientFormContent.tsx,patient.schema.ts}`
- Modify: `features/appointments/AppointmentFormContent.tsx`
- Modify: `locales/{en-US,pt-BR,es-ES}/translation.json`

- [x] **Step 1: API layer** — add the new fields to the models and payloads.

- [x] **Step 2: Settings page**

- Add the clinic details and the **Reminders** section. Hours and language stay editable while
  reminders are off.
- Show the API's message with `getApiErrorMessage` when saving fails.
- Until the settings load, saving must not send default values for the new fields. The form already
  starts with default hours, which would overwrite real ones.

- [x] **Step 3: Patient form**

Add the checkbox, checked for new patients. Wait for the patient to load before allowing a save, or an
opted-out patient could be opted in again.

- [x] **Step 4: Appointment form**

Show one line with the result. Treat `Sending` and `Retrying` as "being sent". Map each reason to its
own text, with a general one for unknown values. Format `reminderUpdatedAt` with the clinic's
`timeZoneId`.

- [x] **Step 5: Locales** — add identical keys to the three bundles.

- [x] **Step 6: Verify**

```bash
npm run lint
```

```bash
npm run build
```

Then, in the browser with Mailpit running:

- Turn reminders on without a clinic name and without a mail server: each shows a clear message.
- Turn them on, book an appointment inside the window for each case, and compare the line in the
  appointment with the Mailpit inbox.
- Opt a patient out, save, reopen the form and save again: the patient stays opted out.
- Staff and Doctor see the result, and only Admin sees the settings.
- Check the three languages, both themes and mobile width.

- [x] **Step 7: Open the PR**

---

## Closing

- [x] Close #70 by hand after the five PRs merge.
- [x] Update the spec's status, this plan's checkboxes and the README's feature list, and add any
  deviation to the spec.
