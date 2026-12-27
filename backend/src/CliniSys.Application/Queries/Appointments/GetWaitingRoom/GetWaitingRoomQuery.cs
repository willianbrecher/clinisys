using CliniSys.Application.Common.Interfaces;

namespace CliniSys.Application.Queries.Appointments.GetWaitingRoom;

/// <summary>Query for the patients waiting or being seen today.</summary>
/// <param name="DoctorId">Optional doctor filter.</param>
public record GetWaitingRoomQuery(Guid? DoctorId) : IQuery<WaitingRoomModel>;
