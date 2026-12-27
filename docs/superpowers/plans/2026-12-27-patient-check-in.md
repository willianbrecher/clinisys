# Patient Check-in and Waiting Room Implementation Plan

> Implement task-by-task, in order. Steps use checkbox (`- [ ]`) syntax for tracking. **Merge each
> task's PR before starting the next.**

**Goal:** Track patients from arrival to the end of the visit and show the waiting room (#72).
Spec: `docs/superpowers/specs/2026-12-27-patient-check-in.md`.

**Tech Stack:** .NET 8/C# 12, EF Core and NUnit (Task 1); React 18 and TypeScript (Task 2).

## Global Constraints

- Three PRs, all `Refs #72`. Close #72 by hand once all have merged.
- Label `enhancement` for code and `documentation` for docs, assignee `willianbrecher`.
- XML doc comments on public backend types, as in the surrounding code. No other comments unless they
  explain a non-obvious WHY.

---

### Task 0: Docs PR

**Branch:** `feature/72-patient-check-in-spec`

- [x] Commit the spec and this plan, then open the PR with label `documentation`.

---

### Task 1: Backend

**Branch:** `feature/72-patient-check-in-backend`

**Files** (under `backend/src` unless noted):
- Modify: `CliniSys.Domain/Enums/AppointmentStatus.cs`, `Entities/Appointment.cs`, `AppDbContext.cs`
- Add: `CliniSys.Application/Common/Scheduling/AppointmentStatusPolicy.cs`
- Add: `CliniSys.Application/Common/Exceptions/ForbiddenException.cs`; modify `ExceptionMiddleware.cs`
- Modify: `Commands/Appointments/UpdateAppointmentStatus/`, `RescheduleAppointment/` (handler)
- Add: `Commands/Appointments/UndoAppointmentStatus/`, `Queries/Appointments/GetWaitingRoom/`
- Modify: `GetAppointmentsQueryHandler.cs`, `AppointmentRepository.cs` and its interface, `Repository.cs`
- Modify: `AppointmentsController.cs`; add `Requests/Appointments/UndoAppointmentStatusRequest.cs`
- Add: migration `AddPatientCheckIn` (generated)
- Tests: `backend/test/CliniSys.Application.Tests/Appointments/`

- [x] **Step 1: Entity and migration**

Add `Arrived` and `InProgress` **after `NoShow`**, or the numbers already stored would change meaning.
Add the four fields in spec §4.2, with the `utcKind` treatment that `CreatedAt` gets for the three
times. They are nullable, so no defaults are needed.

Map the concurrency token in `AppDbContext`:

```csharp
e.Property<uint>("Version").IsRowVersion();
```

Npgsql maps it to the system column `xmin`. Check that the generated migration doesn't try to create
that column.

- [x] **Step 2: Status rules, tests first**

`AppointmentStatusPolicy` holds the table in spec §4.1. The update handler:

1. Loads the appointment (404 if missing).
2. For a doctor, throws `ForbiddenException` unless the appointment is theirs and the target is
   `InProgress` or `Completed`. This comes before the "nothing changed" case, so the answer reveals
   nothing about other doctors' appointments.
3. Does nothing when the status is already the requested one.
4. Checks the transition, and the clinic's current date through `IClinicClock` for `Arrived` and
   `InProgress`.
5. Records the times with `TimeProvider`, and `StatusBeforeVisit`.

The controller passes the doctor's ID in the command, and returns 403 for a doctor account without the
`doctorId` claim. The existing tests that go through every pair of statuses must cover the new values.

- [x] **Step 3: Undo, tests first**

`UndoAppointmentStatusCommand(Id, Status, ActingDoctorId)` follows spec §4.3. A doctor can only undo
`InProgress` on their own appointments. When undoing goes back to `Scheduled` or `Confirmed`, clear
`StatusBeforeVisit` too.

- [x] **Step 4: Two people at once**

In `Repository.SaveChangesAsync`, turn `DbUpdateConcurrencyException` into `ConflictException` ("This
record was changed by someone else. Reload and try again."). Only `Appointment` has a token.

- [x] **Step 5: Waiting room, tests first**

`GetWaitingRoomQuery(DoctorId)` returns the clinic's current date and the items in spec §4.6. Doctors
always get their own ID as the filter, as in `GetAll`, but a doctor without the claim gets 403 here.
Minutes are whole and never negative.

- [x] **Step 6: Existing features, tests first**

- Rescheduling: 409 when `StartsAt` changes on an `Arrived` or `InProgress` appointment.
- `GetActiveByDoctorInRangeAsync` includes the two new statuses.
- `AppointmentModel` gains the three times.

- [x] **Step 7: Verify**

Run `dotnet test`. Then, against a local PostgreSQL that already has data:

- The migration keeps every existing status, and rolling it back works.
- A full visit records the three times. Completing directly records none.
- Each undo, and the same undo sent twice, which goes back only one step.
- Two status changes at once, and a status change during a reschedule: one works, the other gets 409.
- As a doctor: another doctor's appointment gives 403, and so do check-in, cancelling and no-show.
- With the clinic in `Asia/Tokyo`, "today" follows the clinic and not the server.
- Reminders still go out, and none is sent after check-in.

- [x] **Step 8: Open the PR**

---

### Task 2: Frontend

**Branch:** `feature/72-patient-check-in-frontend`

**Files** (under `frontend/src`):
- Modify: `api/{types,appointments}.ts`
- Add: `features/appointments/appointmentStatus.ts` (colors, allowed changes and permissions, shared by
  every screen)
- Modify: `features/dashboard/DashboardPage.tsx`; add `features/dashboard/WaitingRoom.tsx`
- Modify: `features/appointments/{AppointmentsPage,AppointmentFormContent}.tsx`,
  `appointment.schema.ts`
- Modify: `locales/{en-US,pt-BR,es-ES}/translation.json`

- [x] **Step 1: API layer** — the new statuses, the times, `undoAppointmentStatus` and `getWaitingRoom`.

- [x] **Step 2: Dashboard**

- Load the waiting room first, then today's appointments with the date it returns.
- Refresh every 30 seconds with a timer that does nothing while the page is hidden, and at once on
  `visibilitychange`. Ignore answers that arrive after a newer request.
- Disable an item's buttons while its action is running. Show the API's message when it fails, then
  refresh, because a 409 usually means that someone else was faster.
- Keep the last list when a refresh fails, with a notice.

- [x] **Step 3: Appointment form**

Offer only the allowed statuses, plus the current one. Add **Undo** and the recorded times, formatted
with the clinic's `timeZoneId`, as `ReminderResult` does.

- [x] **Step 4: Calendar and list** — colors for the new statuses with enough contrast for white text,
  and translated statuses in the list.

- [x] **Step 5: Locales** — identical keys in the three bundles.

- [x] **Step 6: Verify**

```bash
npm run lint
```

```bash
npm run build
```

Then, in the browser:

- A full visit with Staff in one session and the doctor in another. Each sees the other's changes within
  30 seconds.
- Each undo, and both users acting on the same patient at once.
- The order and minutes in the waiting room, and more than 20 appointments in a day.
- A doctor sees only their own patients and has no check-in button.
- With the API down, the last list stays with the notice, and it recovers by itself.
- The three languages, both themes and mobile width.

- [x] **Step 7: Open the PR**

---

## Closing

- [x] Close #72 by hand after the three PRs merge.
- [x] Update the spec's status, this plan's checkboxes and the README (features and the Doctor role), and
  add any deviation to the spec.
