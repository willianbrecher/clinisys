using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Scheduling;

namespace CliniSys.Application.Queries.DoctorAvailability.GetAffectedAppointments;

/// <summary>An appointment that time off would overlap.</summary>
/// <param name="Id">Appointment identifier.</param>
/// <param name="PatientName">Patient full name.</param>
/// <param name="StartsAt">Start, as yyyy-MM-ddTHH:mm:ss in the clinic's wall-clock time.</param>
/// <param name="DurationMinutes">Duration in minutes.</param>
public record AffectedAppointmentModel(Guid Id, string PatientName, string StartsAt, int DurationMinutes);

/// <summary>Handler for <see cref="GetAffectedAppointmentsQuery"/>.</summary>
public class GetAffectedAppointmentsQueryHandler
    : IQueryHandler<GetAffectedAppointmentsQuery, IReadOnlyList<AffectedAppointmentModel>>
{
    private readonly IDoctorRepository _doctors;
    private readonly IAppointmentRepository _appointments;

    /// <summary>Initialises the handler.</summary>
    /// <param name="doctors">Doctor repository.</param>
    /// <param name="appointments">Appointment repository.</param>
    public GetAffectedAppointmentsQueryHandler(IDoctorRepository doctors, IAppointmentRepository appointments)
    {
        _doctors = doctors; _appointments = appointments;
    }

    /// <summary>Returns the scheduled and confirmed appointments in the range.</summary>
    /// <param name="request">Doctor and range.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The affected appointments, ordered by start.</returns>
    public async Task<IReadOnlyList<AffectedAppointmentModel>> Handle(
        GetAffectedAppointmentsQuery request, CancellationToken cancellationToken)
    {
        _ = await _doctors.GetByIdAsync(request.DoctorId, cancellationToken)
            ?? throw new NotFoundException($"Doctor {request.DoctorId} not found.");

        var appointments = await _appointments.GetActiveByDoctorInRangeAsync(
            request.DoctorId, request.StartsAt, request.EndsAt, cancellationToken);
        return appointments.Select(a => new AffectedAppointmentModel(
            a.Id, a.Patient.FullName, a.StartsAt.ToWallClockString(), a.DurationMinutes)).ToList();
    }
}
