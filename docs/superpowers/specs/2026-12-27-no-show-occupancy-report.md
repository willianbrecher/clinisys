# CliniSys — No-show and Occupancy Report Spec

Date: 2026-12-27
Status: Shipped — PRs [#110](https://github.com/willianbrecher/clinisys/pull/110) (docs), [#111](https://github.com/willianbrecher/clinisys/pull/111) (backend) and [#112](https://github.com/willianbrecher/clinisys/pull/112) (frontend), all merged by 2026-12-27
Plan: [2026-12-27-no-show-occupancy-report.md](../plans/2026-12-27-no-show-occupancy-report.md)
Issue: [#73](https://github.com/willianbrecher/clinisys/issues/73)

## 1. Goal

Show how many appointments are missed or cancelled and how full each doctor's schedule is, so the clinic
can tell whether reminders and scheduling changes are working.

## 2. Decisions

Answered by the user on 2026-12-27:

| Question | Decision |
|---|---|
| Who sees the report | Admin and Staff see the whole clinic. Doctors see only their own figures |
| Past appointments without an outcome | Shown separately and left out of the no-show and cancellation rates, with a notice so staff can correct them |
| What fills the schedule | Every appointment except cancelled ones. Missed appointments count, since the time was booked |
| CSV export | Not in this version |

Proposed in this spec and approved with it:

| Question | Decision |
|---|---|
| Period | Whole days, at most 366, ending yesterday at the latest. Today is still changing, so it would distort the rates |
| Doctor without working hours set | Uses the clinic's opening hours, which is when they can be booked today |
| Doctor who joined recently | Their available time counts from the day of their first appointment, since the system doesn't record when they joined |
| Past working hours | Today's hours are used for the whole period, because changes to them aren't recorded. The page says so |

## 3. State before this work — confirmed

- Nothing summarizes appointments. The dashboard and the waiting room only cover today.
- Appointments, working hours, time off and opening hours hold all the data the report needs. Neither a
  migration nor new recorded data is necessary.
- The appointment list has no date or status filter, so staff have no practical way to find old
  appointments without an outcome.
- Rescheduling changes the same appointment. The original time is lost, so a rescheduled appointment
  counts once, at its new time, and isn't a cancellation.
- `Doctor.IsActive` exists, but nothing in the app changes it.

## 4. Definitions

An appointment belongs to the period when it starts in it, in the clinic's local time.

| Figure | Definition |
|---|---|
| Completed, missed, cancelled | Appointments with status `Completed`, `NoShow` and `Cancelled` |
| No outcome | Appointments still `Scheduled`, `Confirmed`, `Arrived` or `InProgress` |
| No-show rate | Missed ÷ (completed + missed) |
| Cancellation rate | Cancelled ÷ (completed + missed + cancelled) |
| Occupancy | Booked time ÷ available time |

- **Booked time:** the time taken by every appointment that wasn't cancelled, including those with no
  outcome.
- **Available time:** the doctor's working hours within the clinic's opening hours, on its open days,
  minus time off. Time booked outside those hours is added, so occupancy never goes over 100%. This
  happens when hours changed later or time off was entered over an existing appointment.
- Overlapping time counts once, both in appointments and in time off.
- The clinic's rates come from the summed totals, not from an average of the doctors' rates.
- A rate with nothing to divide by is empty, not 0%.

Example: 40 completed, 10 missed, 5 cancelled and 3 without an outcome give a no-show rate of
10 ÷ 50 = 20% and a cancellation rate of 5 ÷ 55 = 9.1%.

## 5. Backend design

`GET /api/reports/appointments?from=2026-12-01&to=2026-12-26&doctorId=…`, with both dates included.

- 400 when a date is missing, `from` is after `to`, the period is over 366 days or `to` is after
  yesterday in the clinic's time zone.
- Doctors always get their own figures, whatever `doctorId` says. A doctor account without a linked
  doctor gets 403, as in the waiting room.
- An unknown `doctorId` returns 404.

The response has:

- `totals`: the counts, booked and available minutes, and the three rates, empty when undefined.
- `doctors`: the same figures for each doctor, by name. It includes every active doctor who had an
  appointment by the end of the period, plus inactive ones with appointments in it. Inactive doctors'
  available time is only what was booked, because it isn't known when they left.
- `unresolved`: the 50 oldest appointments with no outcome in the period, as `AppointmentModel`. The full
  count is in `totals`.

Totals are calculated on the server. The query reads only the doctor, start, duration and status of each
appointment, and the calculation lives in a class of its own that doesn't touch the database.

## 6. Frontend design

A **Reports** page at `/reports`, in the main menu for the three roles.

1. **Filters:** last 7 days, last 30 days (default), last month or chosen dates, plus the doctor, for
   Admin and Staff. "Yesterday" follows the clinic's time zone.
2. **Rates:** three cards with no-show, cancellation and occupancy. Each shows its definition below the
   number and the figures behind it, such as "10 of 50".
3. **Totals by status:** completed, missed, cancelled and no outcome.
4. **By doctor:** a table with the same figures, shown to Admin and Staff when no doctor is chosen. On
   mobile it becomes a list of cards.
5. **No outcome:** shown only when there are any. It explains that these are out of the rates and lists
   the appointments, each opening the existing form. Doctors open the read-only view.

- Changing a filter while the report loads must never show the figures of the earlier choice. An error
  shows a message with a button to try again.
- After correcting an appointment, returning to the report keeps the same filters, so they are kept in
  the page's address.
- A note says that occupancy uses the current working hours.
- New texts in `en-US`, `pt-BR` and `es-ES`. Percentages follow the user's language.

## 7. Tests

NUnit:

- **Rates:** each definition in §4, empty divisions, and clinic totals against per-doctor figures.
- **Available time:** several periods in a day, clinic hours shorter than the doctor's, closed days,
  partial and overlapping time off, a doctor without working hours, a first appointment in the middle of
  the period, and time booked outside the available hours.
- **Period:** each rejection, and "yesterday" with the clinic in another time zone.

Against PostgreSQL with the real API: known data compared with figures worked out by hand, the first and
last minute of the period, permissions for the three roles, and a year with 20,000 appointments. In the
browser: every filter, correcting an appointment and coming back, the three languages, both themes and
mobile width.

## 8. Non-goals

- CSV or PDF export, and scheduled reports by email.
- Charts, trends and comparison between periods.
- Waiting times and visit length, although the times recorded since
  [#72](https://github.com/willianbrecher/clinisys/issues/72) make them possible.
- Rates by patient, appointment type or health plan, or by whether a reminder was sent.
- A history of working hours, or changing past figures by hand.

## 9. Delivery

| PR | Content |
|---|---|
| Docs | This spec and its plan |
| Backend | The report endpoint and its calculation |
| Frontend | The reports page and its menu item |

All use `Refs #73`, in this order.

## 10. Notes from the implementation

- While a new choice loads, the page hides the earlier figures. The plan said to dim them, but §6 asks
  never to show the figures of an earlier choice.
- With 20,000 appointments in a year and 20 doctors, the API took 0.6 s on the first request and about
  0.15 s after that, on a development machine.
- The three languages, both themes and the mobile width were each checked in the browser, but not in
  every combination.
- The doctor filter lists the first 100 active doctors, like the other doctor filters. The table by
  doctor has no such limit.
