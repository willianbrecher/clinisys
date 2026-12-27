# CliniSys — Appointment Types Spec

Date: 2026-12-27
Status: Shipped — PRs [#86](https://github.com/willianbrecher/clinisys/pull/86) (docs), [#87](https://github.com/willianbrecher/clinisys/pull/87) (backend) and [#88](https://github.com/willianbrecher/clinisys/pull/88) (frontend), all merged by 2026-12-27
Plan: [2026-12-27-appointment-types.md](../plans/2026-12-27-appointment-types.md)
Issue: [#69](https://github.com/willianbrecher/clinisys/issues/69)

## 1. Goal

Let the clinic keep a list of appointment types (e.g. first visit, follow-up, procedure), each with a
default duration and a color. Staff stop typing the duration for every booking, and the clinic can
tell its visits apart.

## 2. Decisions

Answered by the user on 2026-12-27:

| Question | Decision |
|---|---|
| Can the duration vary per doctor? | No. Each type has one default duration for the whole clinic, which staff can change per appointment. |
| Is the type mandatory? | No. It is optional for new appointments, and existing ones stay without a type. |
| How does the type's color fit with the status color in the calendar? | The background keeps showing the status. The type appears as a colored stripe on the left edge, plus its name. |

## 3. Current state — confirmed

- `Appointment` has `DurationMinutes` and `Notes`, and nothing that identifies the kind of visit.
- The form starts new appointments at 30 minutes. Both validators accept 5 to 480 minutes.
- In the calendar, `STATUS_COLORS` sets both the background and the border of each event.
- `GetPagedAsync` filters by doctor, patient, date and status, on the server.
- `HealthPlan` is the closest existing example of a managed list: an entity with `IsActive`, a
  repository, commands, queries, a controller, and a page with nested dialog routes. It has no way to
  reactivate a record.

## 4. Rules

1. A type has a name, a default duration, a color and an active flag.
2. Only Admin can create, edit, deactivate and reactivate types. Types are never deleted.
3. Names are unique, ignoring case and surrounding spaces, and inactive types count too.
4. Selecting a type in the form fills in its default duration, replacing the current one. Staff can
   change it afterwards. Clearing the type keeps the duration.
5. Editing a type's duration doesn't change appointments already booked. Its name and color are read
   from the type, so changes to those appear on every appointment that uses it.
6. An inactive type can't be assigned to an appointment. Appointments that already have it keep it,
   including when they are rescheduled.
7. The type never affects whether a time is available. Only the duration does, as today.

## 5. Backend design

### 5.1 Data model

New entity `AppointmentType`:

| Field | Type | Notes |
|---|---|---|
| `Id` | `Guid` | Primary key |
| `Name` | `string` | Required, up to 100 characters, stored trimmed |
| `DefaultDurationMinutes` | `int` | 5 to 480 |
| `Color` | `string` | `#RRGGBB` |
| `IsActive` | `bool` | Defaults to true |

`Appointment` gains a nullable `AppointmentTypeId` and its navigation property, with
`DeleteBehavior.Restrict` as in the other appointment references.

The migration `AddAppointmentTypes` creates the table and the nullable column, so existing
appointments are unaffected. No types are created by default.

### 5.2 Managing types

`/api/appointment-types`:

| Method and path | Roles | Behavior |
|---|---|---|
| `GET ?includeInactive` | Any signed-in user | Types ordered by name; active only by default |
| `POST` | Admin | Creates a type, returns 201 with its ID |
| `PUT /{id}` | Admin | Replaces the name, duration, color and active flag, returns 204 |

- The list isn't paginated, because a clinic has few types.
- The active flag is part of `PUT`, so deactivating and reactivating need no extra endpoints. It is
  required there, so a request that leaves it out is rejected instead of deactivating the type.
- Doctors can read the list because they can also filter their own appointments by type.
- A repeated name returns 409, and an unknown ID returns 404. The name is checked in the handlers, so
  two simultaneous requests could still create a duplicate. It would be harmless and can be renamed.

### 5.3 Appointments

- `CreateAppointmentCommand` and `RescheduleAppointmentCommand`, with their request bodies, gain an
  optional `AppointmentTypeId`. On reschedule it replaces the current type, so null removes it.
- Both handlers check a type that is being newly assigned: an unknown one returns 404 and an inactive
  one 409. Reschedule skips the check when the type doesn't change (rule 6).
- `GetAppointmentsQuery` gains an optional `AppointmentTypeId` filter, applied in `GetPagedAsync`
  before pagination.
- `AppointmentModel` gains `AppointmentTypeId`, `AppointmentTypeName` and `AppointmentTypeColor`, all
  nullable. The calendar and list then need no second request.

## 6. Frontend design

### 6.1 Managing types

- New page `/appointment-types`, Admin only, under **Administration** in the menu. It uses nested
  `new` and `:id/edit` dialog routes, like health plans.
- The list shows the color, name, default duration and whether the type is active, including inactive
  ones. It has no search or pagination.
- The form has a name, a duration, a color and, when editing, an "active" checkbox. The color is
  chosen from a fixed set of eight. Each one has a translated name, so it doesn't depend on
  color alone.

### 6.2 Appointment form

- A **Type** field appears above the start time. It offers a "no type" option and the active types.
- When editing, the appointment's current type is also offered if it is inactive.
- The field is hidden when there is nothing to choose, so clinics that don't use types see no change.
- The duration is only filled in when the user changes the type, never when an appointment is loaded.
  The availability check from #68 already follows the duration, so it runs again by itself.
- Follow the existing `optionsLoaded` rule: reset the form only after the types are loaded, or the
  field opens blank (#33).

### 6.3 Calendar

- Events with a type get a stripe in its color on the left edge, separated from the background by a
  thin light line so it stays visible when both colors are similar.
- The type's name is added to the event's text. This applies to the month, week and day views.
- The name comes last, so narrow events often cut it off. Hovering over an event with a type shows its
  full text.
- Events without a type look as they do today. Time off from #68 is unaffected.

### 6.4 List

- A **Type** column shows the color and the name, also on mobile cards. The column and the filter are
  hidden while the clinic has no types.
- A type filter appears in the list view only, and includes inactive types so past appointments can be
  found. In the calendar, hiding other types would make booked times look free.
- Changing the filter returns to page 1 and combines with the doctor filter.

### 6.5 Locales

Add an `appointmentTypes` section to `en-US`, `pt-BR` and `es-ES`, with identical keys. Type names are
entered by the clinic and aren't translated.

## 7. Tests

NUnit, in `CliniSys.Application.Tests`:

- **Type validators:** empty and long names, duration limits, valid and malformed colors.
- **Type handlers:** create, edit, deactivate and reactivate; repeated name with different case or
  spaces; saving a type without changing its name; unknown ID.
- **Create and reschedule:** save with a type and without one; reject unknown and inactive types
  without saving; keep an unchanged inactive type; remove a type.
- **Query:** the filter reaches the repository, and the model has the type's name and color, or nulls.

The frontend has no test runner, so its behavior is checked manually. Against a local PostgreSQL, also
check that the migration keeps existing appointments, that the filter combines with pagination, and
that a Doctor or Staff user gets 403 when writing types.

## 8. Prerequisite: lost appointment notes

Editing an existing appointment's notes used to lose the change, because the reschedule endpoint had no
notes field ([#84](https://github.com/willianbrecher/clinisys/issues/84)). The fix changed the same
request, command and handler as §5.3, so it was merged first, in [#85](https://github.com/willianbrecher/clinisys/pull/85).

The two fields behave differently when a reschedule request leaves them out: the notes are kept, but the
type is removed.

## 9. Non-goals

- Durations, prices or available types per doctor.
- Changing the type of an appointment that can no longer be rescheduled, such as a past one.
- Filtering by "no type".
- Figures per type, which belong to the report in #73.
- Default types created with the system.

## 10. Delivery

| PR | Content |
|---|---|
| Docs | This spec and its plan |
| Backend | Entity, migration, type endpoints, appointment changes and tests |
| Frontend | Types page, appointment form, calendar and list |

All use `Refs #69`. The backend PR lands before the frontend one.
