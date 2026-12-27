using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Scheduling;
using CliniSys.Domain.Enums;
using MediatR;

namespace CliniSys.Application.Commands.Appointments.UndoAppointmentStatus;

/// <summary>Handler for <see cref="UndoAppointmentStatusCommand"/>.</summary>
public class UndoAppointmentStatusCommandHandler : ICommandHandler<UndoAppointmentStatusCommand, Unit>
{
    private readonly IAppointmentRepository _repo;

    /// <summary>Initialises the handler.</summary>
    /// <param name="repo">Appointment repository.</param>
    public UndoAppointmentStatusCommandHandler(IAppointmentRepository repo) => _repo = repo;

    /// <summary>Goes back one step and erases the time recorded by it.</summary>
    /// <param name="request">Undo command.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see cref="Unit.Value"/>.</returns>
    public async Task<Unit> Handle(UndoAppointmentStatusCommand request, CancellationToken cancellationToken)
    {
        var appointment = await _repo.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"Appointment {request.Id} not found.");

        AppointmentStatusPolicy.EnsureCanAct(appointment, request.ActingDoctorId,
            allowedForDoctors: request.Status == AppointmentStatus.InProgress);

        if (request.Status is not (AppointmentStatus.Arrived or AppointmentStatus.InProgress))
            throw new ConflictException("Only a check-in or the start of a visit can be undone.");
        if (appointment.Status != request.Status)
            throw new ConflictException("The appointment's status has changed. Reload and try again.");

        if (request.Status == AppointmentStatus.InProgress)
            appointment.VisitStartedAt = null;
        else
            appointment.ArrivedAt = null;

        if (appointment.ArrivedAt is not null)
        {
            appointment.Status = AppointmentStatus.Arrived;
        }
        else
        {
            appointment.Status = appointment.StatusBeforeVisit ?? AppointmentStatus.Scheduled;
            appointment.StatusBeforeVisit = null;
        }

        _repo.Update(appointment);
        await _repo.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
