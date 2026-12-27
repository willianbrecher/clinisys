using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Models;
using MediatR;

namespace CliniSys.Application.Commands.DoctorAvailability.ReplaceWorkingPeriods;

/// <summary>Command to replace a doctor's weekly schedule.</summary>
/// <param name="DoctorId">Doctor identifier.</param>
/// <param name="Periods">The new periods. An empty list makes the doctor follow the clinic hours.</param>
public record ReplaceWorkingPeriodsCommand(
    Guid DoctorId, IReadOnlyList<WorkingPeriodModel> Periods) : ICommand<Unit>;
