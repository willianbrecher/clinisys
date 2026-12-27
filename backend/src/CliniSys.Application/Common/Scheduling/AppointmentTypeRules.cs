using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces.Repositories;

namespace CliniSys.Application.Common.Scheduling;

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
