# CliniSys — Appointment Reminders by Email Spec

Date: 2026-12-27
Status: Shipped — PRs [#92](https://github.com/willianbrecher/clinisys/pull/92) (docs), [#93](https://github.com/willianbrecher/clinisys/pull/93) and [#94](https://github.com/willianbrecher/clinisys/pull/94) (backend), [#95](https://github.com/willianbrecher/clinisys/pull/95) (configuration) and [#98](https://github.com/willianbrecher/clinisys/pull/98) (frontend), all merged by 2026-12-27
Plan: [2026-12-27-appointment-reminders.md](../plans/2026-12-27-appointment-reminders.md)
Issue: [#70](https://github.com/willianbrecher/clinisys/issues/70)

## 1. Goal

Email patients before their appointments to reduce no-shows, and let staff see whether each reminder
was sent. Today the system sends no messages and runs no background work.

## 2. Decisions

| Question | Decision |
|---|---|
| Channel | Email only |
| Language | One for the whole clinic, chosen by Admin |
| Opting out | The patient asks the clinic, and staff change it on the patient's record. The email says so |
| Booked or rescheduled after the reminder was due | No reminder, and the appointment says why |
| Background work | A hosted service inside the API, with no job library |
| Missing clinic details | Add name, address and phone. The time zone already exists since #74 |

A job library would add its own tables and dashboard for what is a single recurring check. The
database already gives what this needs: a record of each reminder that survives restarts.

## 3. Rules

1. Reminders are off by default. Admin turns them on and chooses how many hours before the
   appointment they are sent, from 1 to 168. The default is 24. There is one reminder per booked time.
2. Turning reminders on requires a clinic name and a configured mail server.
3. Only future appointments that are Scheduled or Confirmed are reminded.
4. A reminder is due when the clinic's local time reaches the start time minus the chosen hours.
5. A due reminder is **skipped**, with the reason recorded, when:
   - the appointment got its current time after the reminder was due;
   - the patient opted out, is inactive or has no email.
6. Moving an appointment to another time allows a new reminder for that time. Changing only its
   duration, notes or type doesn't.
7. **A reminder is never sent twice.** If the API stops halfway through a send, that reminder is marked
   as failed instead of being tried again, because it may already have gone out.
8. If the API was down when a reminder was due, it is sent once the API is back, as long as the
   appointment is still in the future.
9. Settings changes apply to reminders that haven't been processed yet. Turning reminders on, or
   choosing more hours, can therefore send several at once, for appointments already inside the window.

## 4. Backend design

### 4.1 Data model

`ClinicSettings` gains:

| Field | Type | Notes |
|---|---|---|
| `Name`, `Address`, `Phone` | `string` | Empty by default; up to 200, 300 and 30 characters; single line |
| `RemindersEnabled` | `bool` | Defaults to false |
| `ReminderHoursBefore` | `int` | 1 to 168, defaults to 24 |
| `ReminderLanguage` | `string` | `en-US`, `pt-BR` or `es-ES`; defaults to `pt-BR` |

`Patient` gains `ReceivesReminders` (`bool`, defaults to true, also for existing patients).

`Appointment` gains `ScheduledAt`, the UTC instant when its current start time was set. It is written on
creation and whenever the start time changes. The migration copies it from `CreatedAt`.

New entity `AppointmentReminder`:

| Field | Type | Notes |
|---|---|---|
| `Id` | `Guid` | Primary key |
| `AppointmentId` | `Guid` | Foreign key |
| `ScheduledAt` | `DateTime` | The appointment's `ScheduledAt` when the reminder was processed |
| `Status` | enum | `Sending`, `Retrying`, `Sent`, `Failed`, `Skipped` |
| `Reason` | enum? | Why it was skipped or failed (§4.3) |
| `Attempts` | `int` | |
| `UpdatedAt` | `DateTime` | UTC; for `Sent`, when it was sent |

- A **unique index** on `AppointmentId` and `ScheduledAt` is what prevents a second reminder, even with
  two API instances running.
- It is a separate table because the appointment handlers save the whole row. A status change made
  while a reminder is being sent would otherwise erase its result and cause a second email.
- Keying by `ScheduledAt`, not by the start time, covers an appointment moved from A to B and back to
  A: the patient is reminded of A again, because the last email they got said B.

### 4.2 Processing

A `BackgroundService` checks once a minute, starting after migrations have run. Each pass has its own
scope and does nothing if reminders are off. If the mail server isn't configured, it logs a warning and
leaves the reminders pending.

1. Mark as failed (`Interrupted`) any reminder left in `Sending` for more than 10 minutes.
2. Find due appointments without a reminder for their current `ScheduledAt`, and those in `Retrying`
   whose wait is over. Process at most 100 per pass, soonest first.
3. Record a skip when rule 5 applies.
4. Otherwise save the reminder as `Sending` **before** contacting the mail server. If the unique index
   rejects it, another instance has it, so move on.
5. Send, then save the result.

- Due times are compared in the clinic's local time through `IClinicClock`, like the other appointment
  rules. `ScheduledAt` is converted to that time zone for rule 5.
- An error in one reminder doesn't stop the others. An error in a pass is logged and the next pass runs
  normally; left unhandled, it would shut down the whole API.
- Before a retry, the appointment and patient are checked again. If the appointment was cancelled, moved
  or has started, the reminder is closed as failed with its last reason. If the patient has since opted
  out, become inactive or lost their email, it is closed as skipped with that reason.

### 4.3 Failures

| What happened | Result |
|---|---|
| Can't connect or sign in, or the server refuses temporarily (4xx) | `Retrying`: up to 3 attempts, 5 and 15 minutes apart, then `Failed` (`MailServer`) |
| The server refuses permanently (5xx), or the address is invalid or not supported by the server | `Failed` (`Rejected`) |
| The connection drops while the message is being sent | `Failed` (`Interrupted`), since it may have been accepted |

Skip reasons are `BookedTooLate`, `OptedOut`, `NoEmail` and `InactivePatient`.

"Sent" means that the mail server accepted the message. A later bounce isn't detected.

### 4.4 Sending email

- `IEmailSender` in Application, implemented in Infrastructure with **MailKit**. Microsoft advises
  against its own `SmtpClient` for new development.
- Configuration comes only from environment variables: `Email__Host`, `Email__Port`, `Email__Security`
  (`None`, `StartTls` or `Tls`), `Email__Username`, `Email__Password` and `Email__FromAddress`. The
  server counts as configured when the host and sender address are set. Username and password are
  optional, for servers that don't need them.
- An invalid port, security mode or sender address stops the API at startup, instead of falling back to
  something else, such as an unencrypted connection.
- Connecting and sending time out after 30 seconds.
- **Logs contain the appointment ID, the result and the server's status code only.** They never contain
  credentials, the patient's name or address, or the server's reply, which often repeats the address.

### 4.5 Message

Plain text, in the clinic's language, with the clinic name as the sender name:

> **Subject:** Lembrete de consulta — Clínica Exemplo
>
> Olá, Ana Lima.
>
> Lembramos que você tem uma consulta marcada:
>
> Data: terça-feira, 5 de janeiro de 2027
> Horário: 14:30
> Profissional: Dr. Bruno Reis
>
> Clínica Exemplo
> Rua das Flores, 100
> (11) 5555-0100
>
> Para remarcar, cancelar ou deixar de receber lembretes, entre em contato com a clínica.
> Este é um e-mail automático.

- Empty address or phone lines are left out.
- The message never includes the appointment type, the doctor's specialty or the notes. Email can be
  read by other people, and those would reveal health information.
- The production image includes `icu-data-full`. Without it, Alpine only has English date formats.
- Texts live in the existing `Locales` files. `IMessageLocalizer` reads the language of the current
  request, which doesn't exist here, so the sender picks the language explicitly.

### 4.6 API changes

- `GET` and `PUT /api/clinic-settings` include the new settings. On `PUT` they are optional and null
  keeps the current value, like `timeZoneId`. An empty string clears the address or phone, or the
  name while reminders are off.
- Turning reminders on without a clinic name or a configured mail server returns 409 with the reason.
  The server is checked only at that moment, so losing its configuration later doesn't block other
  settings.
  `GET` is public because the login page uses it, so it must not reveal the mail configuration.
- Creating, updating and reading patients include `receivesReminders`. It is optional when writing: null
  means true on creation and unchanged on update.
- `AppointmentModel` gains `reminderStatus`, `reminderReason` and `reminderUpdatedAt`, all null until a
  reminder is processed for the current time.

### 4.7 Local testing

- `docker-compose.dev.yml` gains **Mailpit**, a mail catcher that delivers nothing. It is available
  only from the same machine, with its inbox at `http://localhost:8025`.
- `appsettings.Development.json` points to it, so development never reaches real patients unless
  someone changes the server on purpose.
- The production `docker-compose.yml` passes the `Email__*` variables from `.env`, and `.env.example`
  documents them. They are empty by default.

## 5. Frontend design

### 5.1 Settings

- New fields for the clinic's name, address and phone.
- New **Reminders** section with an on/off checkbox, the hours before and the language.
- The page must show the API's message when saving fails, instead of today's generic one, so Admin
  knows what is missing. Those messages are in English, like the API's others.
- Save is disabled until the settings load, so a failed load can't overwrite them.

### 5.2 Patient form

A **Receives appointment reminders by email** checkbox, checked for new patients. Save is disabled until
an existing patient loads, so an opted-out patient can't be opted in again by accident.

### 5.3 Appointment form

One line with the reminder's result, on the edit and detail views, for example "Reminder sent on
01/04/2027, 14:30" or "Reminder not sent: the patient had no email". Times use the clinic's time zone.
Nothing is shown before the reminder is processed. `Sending` and `Retrying` both show as being sent.

### 5.4 Locales

New keys in `en-US`, `pt-BR` and `es-ES`, identical across the three.

## 6. Tests

NUnit, with a fake clock and mail sender:

- **Selection:** due and not yet due, each appointment status, past appointments, reminders off, and a
  clinic time zone different from UTC.
- **Skips:** each reason in rule 5, including a reschedule after the reminder was due.
- **No duplicates:** a second pass, a claim lost to another instance, a reminder left in `Sending`, and
  an appointment moved away and back.
- **Failures:** each row of §4.3, the attempt limit, and an appointment cancelled between attempts.
- **Handlers:** `ScheduledAt` changes only with the start time; settings and patient rules.
- **Message:** the three languages, omitted lines, and no type, specialty or notes.
- **Logs:** no patient name, address or credentials.

Against PostgreSQL and Mailpit: a reminder arrives once, also after restarting the API and with two
instances running; the migration keeps existing data; and a mail server that is down is retried.

Not tested: a real mail provider, and a successful `StartTls` or `Tls` connection. Mailpit was used without
encryption.

## 7. Non-goals

- WhatsApp, SMS or phone, and abstractions to prepare for them.
- Confirming or cancelling from the email, and unsubscribe links. Both need a public page.
- Several reminders per appointment, booking or cancellation emails, and resending by hand.
- Editable or HTML messages, and the clinic's logo.
- Quiet hours. A 2-hour reminder for 08:00 goes out at 06:00.
- A language per patient, and bounce tracking.
- A "send test email" button. Mailpit covers development; in production, a test appointment does.

## 8. Delivery

| PR | Content |
|---|---|
| Docs | This spec and its plan |
| Backend 1 | Clinic details, reminder settings, patient opt-out, `ScheduledAt` and the email sender |
| Backend 2 | Reminder entity, processing, message and the hosted service |
| Configuration | Mailpit, `.env.example`, Compose variables and README |
| Frontend | Settings, patient form and appointment form |

All use `Refs #70`. The backend is split to keep each review small. They land in this order, and nothing
is sent until Admin turns reminders on.
