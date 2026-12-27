# Appointment Types Implementation Plan

> Implement task-by-task, in order. Steps use checkbox (`- [ ]`) syntax for tracking. **Merge
> Task 1's PR before starting Task 2** — the frontend has nothing to call until then.

**Goal:** Let the clinic manage a list of appointment types with a default duration and a color, and
use them when booking (#69).
Spec: `docs/superpowers/specs/2026-12-27-appointment-types.md`.

**Tech Stack:** .NET 8/C# 12, EF Core and NUnit (Task 1); React 18, TypeScript, Yup and
FullCalendar 6 (Task 2).

## Global Constraints

- Three PRs, all `Refs #69`: docs, backend, frontend. Close #69 by hand once all have merged.
- Label `enhancement` for code and `documentation` for docs, assignee `willianbrecher`.
- XML doc comments on public backend types, as in the surrounding code. No other comments unless
  they explain a non-obvious WHY.

## Prerequisite

- [x] **The fix for #84 is merged** ([#85](https://github.com/willianbrecher/clinisys/pull/85)). It
  blocks Task 1, which changes the same reschedule request, command and handler.

---

### Task 0: Docs PR

**Branch:** `feature/69-appointment-types-spec`

- [x] Commit the spec and this plan, then open the PR with label `documentation`.

---

### Task 1: Backend

**Branch:** `feature/69-appointment-types-backend`

**Files** (under `backend/src` unless noted):
- Add: `CliniSys.Domain/Entities/AppointmentType.cs`
- Add: `CliniSys.Application/Common/Interfaces/Repositories/IAppointmentTypeRepository.cs`
- Add: `CliniSys.Application/Common/Scheduling/AppointmentTypeRules.cs`
- Add: `CliniSys.Application/Commands/AppointmentTypes/{CreateAppointmentType,UpdateAppointmentType}/`
- Add: `CliniSys.Application/Queries/AppointmentTypes/GetAppointmentTypes/`
- Add: `CliniSys.Infrastructure/Persistence/Repositories/AppointmentTypeRepository.cs`
- Add: `CliniSys.Api/Controllers/AppointmentTypesController.cs` and `Requests/AppointmentTypes/`
- Add: migration `AddAppointmentTypes` (generated)
- Modify: `Appointment.cs`, `AppDbContext.cs`, `Infrastructure/DependencyInjection.cs`
- Modify: `IAppointmentRepository.cs`, `AppointmentRepository.cs`
- Modify: the create and reschedule commands, handlers and requests, and `AppointmentsController.cs`
- Modify: `GetAppointmentsQuery.cs`, `GetAppointmentsQueryHandler.cs`
- Tests: `backend/test/CliniSys.Application.Tests/{AppointmentTypes,Appointments,TestSupport}/`

- [x] **Step 1: Entity and EF configuration**

Add `AppointmentType` with the fields in spec §5.1. Add `AppointmentTypeId` (`Guid?`) and
`AppointmentType` (nullable navigation) to `Appointment`. In `AppDbContext`, add the `DbSet` and:

```csharp
builder.Entity<AppointmentType>(e =>
{
    e.HasKey(t => t.Id);
    e.Property(t => t.Name).HasMaxLength(100);
    e.Property(t => t.Color).HasMaxLength(7);
});
```

```csharp
e.HasOne(a => a.AppointmentType).WithMany()
 .HasForeignKey(a => a.AppointmentTypeId).OnDelete(DeleteBehavior.Restrict);
```

- [x] **Step 2: Repositories**

`IAppointmentTypeRepository : IRepository<AppointmentType>`, registered in `DependencyInjection.cs`:

```csharp
Task<List<AppointmentType>> GetAllAsync(bool includeInactive, CancellationToken ct = default);
Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken ct = default);
```

- `GetAllAsync` orders by name.
- `NameExistsAsync` compares both sides with `ToLower()` and includes inactive types. Don't use
  `ILike`: a name containing `%` or `_` would be treated as a pattern.
- In `AppointmentRepository.GetPagedAsync`, include `AppointmentType` and add a
  `Guid? appointmentTypeId` filter next to the other ones, before the date-range branch.

- [x] **Step 3: Managing types, tests first**

| Type | Input | Result |
|---|---|---|
| `CreateAppointmentTypeCommand` | `Name`, `DefaultDurationMinutes`, `Color` | `Guid` |
| `UpdateAppointmentTypeCommand` | `Id`, `Name`, `DefaultDurationMinutes`, `Color`, `IsActive` | `Unit` |
| `GetAppointmentTypesQuery` | `IncludeInactive` | list of `AppointmentTypeModel` |

```csharp
public record AppointmentTypeModel(
    Guid Id, string Name, int DefaultDurationMinutes, string Color, bool IsActive);
```

Both validators share the same rules:

```csharp
RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
RuleFor(x => x.DefaultDurationMinutes).InclusiveBetween(5, 480);
RuleFor(x => x.Color).NotNull().Matches(@"\A#[0-9a-fA-F]{6}\z");
```

The handlers trim the name before checking and storing it, and throw `ConflictException` when it is
taken. Update excludes its own ID from that check and throws `NotFoundException` for an unknown one.

- [x] **Step 4: Using a type when booking, tests first**

Both appointment handlers need the same check, so write it once:

```csharp
internal static class AppointmentTypeRules
{
    public static async Task EnsureAssignableAsync(
        this IAppointmentTypeRepository types, Guid id, CancellationToken ct)
    {
        var type = await types.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Appointment type {id} not found.");
        if (!type.IsActive)
            throw new ConflictException("The appointment type is inactive.");
    }
}
```

- Add an optional `Guid? AppointmentTypeId = null` at the end of both commands and both request
  bodies, and pass it through the controller.
- Create runs the check when a type is given. Reschedule runs it only when the type is given and
  differs from the appointment's current one.
- Run the check before saving, and assert in the tests that a rejection saves nothing.
- On reschedule, null removes the type, while null notes stay unchanged (#84). Say so in the XML
  docs of the command and the request.

- [x] **Step 5: Reading and filtering**

Add `AppointmentTypeId` to `GetAppointmentsQuery` and to the controller's `GetAll`. Add
`AppointmentTypeId`, `AppointmentTypeName` and `AppointmentTypeColor` to `AppointmentModel`.
Use named arguments or append the new parameters, so the existing positional calls and the
`GetPagedAsync` substitute in `GetAppointmentsQueryHandlerTests` are updated deliberately.

- [x] **Step 6: Controller**

`api/appointment-types` with the three endpoints in spec §5.2. Class-level `[Authorize]`, and
`[Authorize(Roles = "Admin")]` on `POST` and `PUT`. With no `GET /{id}`, `POST` points
`CreatedAtAction` at the list, as `AppointmentsController.Create` does.

- [x] **Step 7: Migration**

From `backend/src/CliniSys.Infrastructure`:

```bash
dotnet ef migrations add AddAppointmentTypes --startup-project ../CliniSys.Api
```

Check that it only creates the table, the nullable column, its index and the foreign key.

- [x] **Step 8: Verify**

Run `dotnet test` from `backend/`. On a machine with only a newer .NET runtime, prefix it with
`DOTNET_ROLL_FORWARD=Major`. Then, against a local PostgreSQL:

- The migration applies to a database that already has appointments, and they are returned with a
  null type.
- Create, edit, deactivate and reactivate a type. A name that differs only in case or outer spaces
  returns 409.
- Book with an active type, an inactive one (409) and an unknown one (404).
- Deactivate a type in use, then reschedule its appointment: it keeps the type. Then remove it.
- Filter by type with a page size of 1: the items and the total count are both right.
- Staff and Doctor get 200 when reading types and 403 when writing them.

- [x] **Step 9: Open the backend PR**

---

### Task 2: Frontend

**Branch:** `feature/69-appointment-types-frontend`

**Files** (under `frontend/src`):
- Add: `api/appointmentTypes.ts`
- Add: `features/appointmentTypes/{AppointmentTypesPage,AppointmentTypeFormContent}.tsx`
- Add: `features/appointmentTypes/appointmentType.schema.ts`, `features/appointmentTypes/colors.ts`
- Modify: `api/types.ts`, `api/appointments.ts`, `App.tsx`, `components/AppLayout.tsx`
- Modify: `features/appointments/{AppointmentsPage,AppointmentFormContent}.tsx`, `appointment.schema.ts`
- Modify: `locales/{en-US,pt-BR,es-ES}/translation.json`

- [x] **Step 1: API layer**

Add the types matching Task 1's models, one function per endpoint, and `appointmentTypeId` to the
appointment filters and to the create and reschedule payloads.

- [x] **Step 2: Types page**

- Add the `/appointment-types` route for Admin with nested `new` and `:id/edit`, and its link under
  **Administration**.
- There is no `GET /{id}`, so the edit form finds the type in the list loaded with
  `includeInactive=true`.
- `colors.ts` holds the eight colors and their translation keys. None repeats a color from
  `STATUS_COLORS`. The picker is a radio group whose options have a translated accessible name.
- If a saved color isn't in the set, offer it too, so editing other fields doesn't change it.
- Show the backend's message when a save fails, with `getApiErrorMessage`, so a repeated name is
  explained.

- [x] **Step 3: Appointment form**

- Load the active types together with patients and doctors, before `optionsLoaded` is set (#33).
- Build the options from those plus the appointment's own type when it isn't among them, using the
  ID and name in `AppointmentModel`. Hide the field when that list is empty.
- Fill in the duration in the field's `onChange`, not in an effect, so loading an appointment never
  overwrites it. Validate the duration again if it was showing an error.
- Convert an empty selection to null before sending. On reschedule, always send the type, because
  leaving it out removes it.

- [x] **Step 4: Calendar**

- Append the type's name to the event title.
- Draw the stripe in `eventDidMount`, by setting the element's left border and a background image
  for the light line. FullCalendar sets the background color and the shadow itself.
- Set the element's `title` to the event's text, because narrow events cut the type's name off.
- `eventDidMount` runs only when an event is mounted. Saving an appointment already remounts the
  calendar through `calendarKey`, which covers a changed type. Skip background events.

- [x] **Step 5: List**

- Add the **Type** column and the type on mobile cards.
- Add the filter, shown only in the list view, with all types including inactive ones. Changing it
  returns to page 1. Don't pass it to the calendar's query.
- Hide the column and the filter while the clinic has no types.

- [x] **Step 6: Locales**

Add the `appointmentTypes` section and the menu label to the three bundles, with identical keys.

- [x] **Step 7: Verify**

```bash
npm run lint
```

```bash
npm run build
```

Then, in the browser:

- With no types, the form, calendar and list look as before.
- Create, edit, deactivate and reactivate a type. A repeated name shows a clear error.
- Selecting a type fills in the duration; clearing it keeps the duration. Open an appointment whose
  duration was changed by hand: it isn't overwritten.
- Select a long type near the end of a doctor's shift: the availability error appears at once.
- Edit an appointment with an inactive type and save: the type stays. Then remove it.
- The stripe and name appear in the month, week and day views, in light and dark themes, on short
  events, and with a type color close to the status color.
- Combine the type and doctor filters, including from page 2 of the list.
- As Staff and as a Doctor, the types page is unavailable and the filter works.
- Check the three languages, and the types page and list at mobile width.

- [x] **Step 8: Open the frontend PR**

---

## Closing

- [x] Close #69 by hand after the three PRs merge.
- [x] Update the spec's status, this plan's checkboxes and the README, and add any deviation to the
  spec.
