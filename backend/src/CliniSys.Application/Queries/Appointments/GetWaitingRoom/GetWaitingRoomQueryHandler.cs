using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Queries.Appointments.GetAppointments;
using CliniSys.Domain.Entities;

namespace CliniSys.Application.Queries.Appointments.GetWaitingRoom;

/// <summary>Today's waiting room.</summary>
/// <param name="Date">The clinic's current date.</param>
/// <param name="Items">Patients waiting or being seen, by appointment time.</param>
public record WaitingRoomModel(DateOnly Date, IReadOnlyList<WaitingRoomItemModel> Items);

/// <summary>A patient waiting or being seen.</summary>
/// <param name="Appointment">The appointment.</param>
/// <param name="Minutes">Whole minutes since the check-in or, once being seen, since the visit started.</param>
public record WaitingRoomItemModel(AppointmentModel Appointment, int Minutes);

/// <summary>Handler for <see cref="GetWaitingRoomQuery"/>.</summary>
public class GetWaitingRoomQueryHandler : IQueryHandler<GetWaitingRoomQuery, WaitingRoomModel>
{
    private readonly IAppointmentRepository _appointments;
    private readonly IAppointmentReminderRepository _reminders;
    private readonly IClinicClock _clock;
    private readonly TimeProvider _time;

    /// <summary>Initialises the handler.</summary>
    /// <param name="appointments">Appointment repository.</param>
    /// <param name="reminders">Reminder repository.</param>
    /// <param name="clock">Clinic clock.</param>
    /// <param name="time">Source of the current instant.</param>
    public GetWaitingRoomQueryHandler(
        IAppointmentRepository appointments, IAppointmentReminderRepository reminders, IClinicClock clock, TimeProvider time)
    {
        _appointments = appointments; _reminders = reminders; _clock = clock; _time = time;
    }

    /// <summary>Returns the waiting room of the clinic's current date.</summary>
    /// <param name="request">Doctor filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The waiting room.</returns>
    public async Task<WaitingRoomModel> Handle(GetWaitingRoomQuery request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(await _clock.GetLocalNowAsync(cancellationToken));
        var appointments = await _appointments.GetInClinicAsync(today, request.DoctorId, cancellationToken);
        var reminders = await _reminders.GetCurrentAsync(appointments.Select(a => a.Id).ToList(), cancellationToken);
        var now = _time.GetUtcNow().UtcDateTime;
        return new WaitingRoomModel(today, appointments.Select(a => new WaitingRoomItemModel(
            GetAppointmentsQueryHandler.ToModel(a, reminders.GetValueOrDefault(a.Id)), Minutes(a, now))).ToList());
    }

    private static int Minutes(Appointment appointment, DateTime now)
    {
        var since = appointment.VisitStartedAt ?? appointment.ArrivedAt ?? now;
        return Math.Max(0, (int)(now - since).TotalMinutes);
    }
}
