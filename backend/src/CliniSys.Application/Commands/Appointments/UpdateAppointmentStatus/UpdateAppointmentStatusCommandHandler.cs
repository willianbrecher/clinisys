using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Scheduling;
using CliniSys.Domain.Enums;
using MediatR;

namespace CliniSys.Application.Commands.Appointments.UpdateAppointmentStatus;

/// <summary>Handler for <see cref="UpdateAppointmentStatusCommand"/>. Enforces valid status transitions.</summary>
public class UpdateAppointmentStatusCommandHandler : ICommandHandler<UpdateAppointmentStatusCommand, Unit>
{
    private readonly IAppointmentRepository _repo;
    private readonly IClinicClock _clock;
    private readonly TimeProvider _time;

    /// <summary>Initialises the handler.</summary>
    /// <param name="repo">Appointment repository.</param>
    /// <param name="clock">Clinic clock.</param>
    /// <param name="time">Source of the current instant.</param>
    public UpdateAppointmentStatusCommandHandler(IAppointmentRepository repo, IClinicClock clock, TimeProvider time)
    {
        _repo = repo; _clock = clock; _time = time;
    }

    /// <summary>Validates the transition, updates the status and records the times of the visit.</summary>
    /// <param name="request">Status update command.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see cref="Unit.Value"/>.</returns>
    public async Task<Unit> Handle(UpdateAppointmentStatusCommand request, CancellationToken cancellationToken)
    {
        var appointment = await _repo.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"Appointment {request.Id} not found.");

        AppointmentStatusPolicy.EnsureCanAct(appointment, request.ActingDoctorId,
            allowedForDoctors: request.Status is AppointmentStatus.InProgress or AppointmentStatus.Completed);

        var from = appointment.Status;
        if (from == request.Status) return Unit.Value;

        if (!AppointmentStatusPolicy.CanChange(from, request.Status))
            throw new ConflictException($"Cannot transition from {from} to {request.Status}.");

        if (request.Status is AppointmentStatus.Arrived or AppointmentStatus.InProgress)
        {
            var today = (await _clock.GetLocalNowAsync(cancellationToken)).Date;
            if (appointment.StartsAt.Date != today)
                throw new ConflictException("Patients can only be checked in or seen on the day of the appointment.");
            if (from is AppointmentStatus.Scheduled or AppointmentStatus.Confirmed)
                appointment.StatusBeforeVisit = from;
        }

        var now = _time.GetUtcNow().UtcDateTime;
        switch (request.Status)
        {
            case AppointmentStatus.Arrived: appointment.ArrivedAt = now; break;
            case AppointmentStatus.InProgress: appointment.VisitStartedAt = now; break;
            case AppointmentStatus.Completed when from == AppointmentStatus.InProgress:
                appointment.VisitEndedAt = now; break;
        }

        appointment.Status = request.Status;
        _repo.Update(appointment);
        await _repo.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
