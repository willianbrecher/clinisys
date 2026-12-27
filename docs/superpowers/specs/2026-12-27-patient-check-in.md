# CliniSys — Patient Check-in and Waiting Room Spec

Date: 2026-12-27
Status: Shipped — PRs [#106](https://github.com/willianbrecher/clinisys/pull/106) (docs), [#107](https://github.com/willianbrecher/clinisys/pull/107) (backend) and [#108](https://github.com/willianbrecher/clinisys/pull/108) (frontend), all merged by 2026-12-27
Plan: [2026-12-27-patient-check-in.md](../plans/2026-12-27-patient-check-in.md)
Issue: [#72](https://github.com/willianbrecher/clinisys/issues/72)

## 1. Goal

Show the front desk and the doctor who has arrived, who is being seen and how long each patient has
waited. Record when patients arrive and when visits start and end.

## 2. Decisions

Answered by the user on 2026-12-27:

| Question | Decision |
|---|---|
| Order of the waiting room | By appointment time. The waiting time is shown next to each patient |
| Who starts and finishes a visit | The doctor, for their own appointments; Staff and Admin, for any |
| Undoing a mistake | One step back at a time, erasing the time recorded. A finished visit can't be reopened |

Proposed in this spec and approved with it:

| Question | Decision |
|---|---|
| Live updates or refresh | Refresh every 30 seconds. It is enough for a waiting room and needs no permanent connections |
| Visit without check-in | Allowed. The visit can be started or completed directly, and no arrival time is recorded |
| When a patient can be checked in | Only on the day of the appointment, in the clinic's time zone |

## 3. State before this work — confirmed

- `AppointmentStatus` has `Scheduled`, `Confirmed`, `Completed`, `Cancelled` and `NoShow`, stored as a
  number. No times are recorded.
- Doctors have no way to change a status in the app. In the API, though, `PATCH
  /api/appointments/{id}/status` accepts any logged-in user, so **a doctor can change the status of
  another doctor's appointment**. §4.4 closes this.
- The dashboard lists only the first 20 appointments of the day and has no actions.
- The appointment list shows the status in English in every language.
- Saving an appointment writes the whole row, so two people changing it at once can erase each other's
  changes.

## 4. Backend design

### 4.1 Statuses

Two new values, added **at the end** of the enum because statuses are stored as numbers:

- `Arrived`: checked in and waiting.
- `InProgress`: being seen.

| From | To |
|---|---|
| `Scheduled` | `Confirmed`, `Arrived`, `InProgress`, `Completed`, `Cancelled`, `NoShow` |
| `Confirmed` | `Arrived`, `InProgress`, `Completed`, `Cancelled`, `NoShow` |
| `Arrived` | `InProgress`, `Completed`, `Cancelled` (the patient left, or the doctor can't see them) |
| `InProgress` | `Completed` |

- `Completed`, `Cancelled` and `NoShow` stay final. Repeating the current status still changes nothing.
- Changing to `Arrived` or `InProgress` returns 409 unless the appointment is on the clinic's current
  date.

### 4.2 Times

`Appointment` gains, all optional:

| Field | Set when |
|---|---|
| `ArrivedAt` | It changes to `Arrived` |
| `VisitStartedAt` | It changes to `InProgress` |
| `VisitEndedAt` | It changes from `InProgress` to `Completed` |
| `StatusBeforeVisit` | It leaves `Scheduled` or `Confirmed` for `Arrived` or `InProgress`, to know where undo goes back to |

- Times are real UTC instants from the server, unlike `StartsAt`, which is the clinic's local time.
- Completing without starting records no end time. Staff may do it days later, and that time would
  distort any report. Existing appointments stay without times.

### 4.3 Undo

`POST /api/appointments/{id}/undo-status`, with the status being undone in the body:

| Undoing | Goes back to | Erases |
|---|---|---|
| `InProgress` | `Arrived`, or `StatusBeforeVisit` if there was no check-in | `VisitStartedAt` |
| `Arrived` | `StatusBeforeVisit` | `ArrivedAt` |

- Any other status returns 409. So does a body that doesn't match the current status, so a double click
  doesn't go back two steps.
- An appointment back in `Scheduled` or `Confirmed` follows the normal rules again, reminders included.

### 4.4 Permissions

| Action | Admin, Staff | Doctor |
|---|---|---|
| Check in, confirm, cancel, mark as no-show | Any appointment | No |
| Start and finish a visit, undo the start | Any appointment | Only their own |
| Undo a check-in | Any appointment | No |
| See the waiting room | Whole clinic | Only their own patients |

The API returns 403 otherwise, also for a doctor account without a linked doctor. For doctors, "finish"
is any change to `Completed` that §4.1 allows.

### 4.5 Two people at once

`Appointment` uses PostgreSQL's `xmin` as a concurrency token, which needs no new column. When the row
changed since it was read, the API returns 409 asking the user to reload. This covers status changes,
undo and rescheduling. Sending reminders isn't affected, since it never saves appointments.

### 4.6 Waiting room

`GET /api/appointments/waiting-room` returns the `Arrived` and `InProgress` appointments of the clinic's
current date, with an optional doctor filter for Admin and Staff.

- Ordered by `StartsAt`, then `ArrivedAt`.
- Each item has the appointment, the times and `minutes`: since arrival while waiting, since the start
  while being seen. The server calculates it, so a wrong clock on a computer doesn't matter.
- The response also has the clinic's current date, which the dashboard uses to load today's appointments.
  A computer in another time zone would otherwise show a different day.
- An appointment left open on a previous day leaves the waiting room but stays in the appointment list,
  where it can still be completed.

### 4.7 Effects on existing features

- **Rescheduling:** once the patient has arrived, the start time can't change (409). Undo the check-in
  first.
- **Time off:** the list of affected appointments includes `Arrived` and `InProgress`.
- **Reminders:** none is sent after check-in. The code already looks only at `Scheduled` and
  `Confirmed`.
- **Overlaps:** unchanged. Every status except `Cancelled` takes the doctor's time.
- `AppointmentModel` gains `arrivedAt`, `visitStartedAt` and `visitEndedAt`.

## 5. Frontend design

### 5.1 Dashboard

1. **Waiting room**, at the top. Two groups, *Being seen* and *Waiting*, with the patient, the doctor,
   the appointment time and the minutes. Buttons: **Start**, **Finish** and **Undo**, according to §4.4.
2. **Today's appointments**, as now but without the limit of 20, with the status and a **Check in**
   button for Admin and Staff. Doctors get **Start** here, for patients who weren't checked in.

Both refresh every 30 seconds while the page is visible, when the user returns to it and after each
action. If a refresh fails, the last list stays on screen with a notice that it may be out of date.

### 5.2 Appointment form

- The status field offers only the changes allowed from the current status.
- An **Undo** button appears for `Arrived` and `InProgress`.
- The recorded times are shown, also to doctors, in the clinic's time zone.

### 5.3 Calendar and list

The new statuses get their own colors, different from the current five. The list shows statuses in the
user's language.

### 5.4 Locales

New keys in `en-US`, `pt-BR` and `es-ES`, identical across the three.

## 6. Tests

NUnit:

- **Transitions:** every pair of statuses, the current-date rule across time zones, and which times each
  change records.
- **Undo:** each row of §4.3, with and without check-in, and a repeated request.
- **Permissions:** each row of §4.4, including another doctor's appointment.
- **Waiting room:** order, minutes, the doctor filter, and appointments from other days.
- **Existing features:** rescheduling after arrival, and time off.

Against PostgreSQL: the migration keeps existing statuses, and two changes at once give one success and
one 409. In the browser: a full visit with Staff on one side and the doctor on the other, each undo, the
three languages, both themes and mobile width.

## 7. Non-goals

- A screen for patients, calling the next one, or tickets.
- Self check-in, and walk-in patients without an appointment.
- Sound or browser notifications.
- Editing recorded times by hand, and a history of who changed each status.
- Reports on waiting times. [#73](https://github.com/willianbrecher/clinisys/issues/73) can use these
  times later.

## 8. Delivery

| PR | Content |
|---|---|
| Docs | This spec and its plan |
| Backend | Statuses, times, undo, permissions, concurrency and the waiting room |
| Frontend | Dashboard, appointment form, calendar and list |

All use `Refs #72`, in this order.

## 9. Notes from the implementation

- The generated migration lists the `xmin` column, but Npgsql leaves it out of the SQL because it is a
  system column. The migration only adds the four columns in §4.2.
- Messages that come from the API, such as a rejected status change, are in English in every language.
- The browser checks had one session open at a time, with the other person's changes made through the
  API: a check-in by Staff reached the doctor's open dashboard within 30 seconds, and acting on an
  out-of-date screen showed the reason and corrected the list. Simultaneous changes were tested directly
  against the API.
- The light theme and the mobile width were checked on the dashboard only.
