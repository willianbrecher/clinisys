using System.Security.Claims;
using CliniSys.Api.Requests.DoctorAvailability;
using CliniSys.Application.Commands.DoctorAvailability.CreateTimeOff;
using CliniSys.Application.Commands.DoctorAvailability.DeleteTimeOff;
using CliniSys.Application.Commands.DoctorAvailability.ReplaceWorkingPeriods;
using CliniSys.Application.Queries.DoctorAvailability.GetAffectedAppointments;
using CliniSys.Application.Queries.DoctorAvailability.GetDoctorAvailability;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CliniSys.Api.Controllers;

/// <summary>Endpoints for a doctor's weekly schedule and time off.</summary>
[ApiController, Route("api/doctors/{doctorId:guid}/availability"), Authorize]
public class DoctorAvailabilityController : ControllerBase
{
    private readonly IMediator _mediator;
    /// <summary>Initialises the controller.</summary>
    /// <param name="mediator">MediatR dispatcher.</param>
    public DoctorAvailabilityController(IMediator mediator) => _mediator = mediator;

    /// <summary>Returns the schedule and the time off overlapping a range. Doctors can only read their own.</summary>
    /// <param name="doctorId">Doctor identifier.</param>
    /// <param name="from">Range start.</param>
    /// <param name="to">Range end (exclusive).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The doctor's availability.</returns>
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromRoute] Guid doctorId, [FromQuery] DateTime from, [FromQuery] DateTime to, CancellationToken ct)
    {
        if (User.FindFirstValue("role") == "Doctor"
            && User.FindFirstValue("doctorId") != doctorId.ToString())
            return Forbid();

        return Ok(await _mediator.Send(new GetDoctorAvailabilityQuery(doctorId, from, to), ct));
    }

    /// <summary>Replaces the whole weekly schedule. Staff/Admin only.</summary>
    /// <param name="doctorId">Doctor identifier.</param>
    /// <param name="request">The new schedule.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>No content.</returns>
    [HttpPut("working-periods"), Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> ReplaceWorkingPeriods(
        [FromRoute] Guid doctorId, [FromBody] ReplaceWorkingPeriodsRequest request, CancellationToken ct)
    {
        await _mediator.Send(new ReplaceWorkingPeriodsCommand(doctorId, request.Periods), ct);
        return NoContent();
    }

    /// <summary>Returns the active appointments that time off would overlap. Staff/Admin only.</summary>
    /// <param name="doctorId">Doctor identifier.</param>
    /// <param name="startsAt">Range start.</param>
    /// <param name="endsAt">Range end (exclusive).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The affected appointments.</returns>
    [HttpGet("time-off/affected"), Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> GetAffected(
        [FromRoute] Guid doctorId, [FromQuery] DateTime startsAt, [FromQuery] DateTime endsAt, CancellationToken ct) =>
        Ok(await _mediator.Send(new GetAffectedAppointmentsQuery(doctorId, startsAt, endsAt), ct));

    /// <summary>Registers time off. Existing appointments stay booked. Staff/Admin only.</summary>
    /// <param name="doctorId">Doctor identifier.</param>
    /// <param name="request">Time-off data.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>201 with the new entry's ID.</returns>
    [HttpPost("time-off"), Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> CreateTimeOff(
        [FromRoute] Guid doctorId, [FromBody] CreateTimeOffRequest request, CancellationToken ct)
    {
        var id = await _mediator.Send(
            new CreateTimeOffCommand(doctorId, request.StartsAt, request.EndsAt, request.Reason), ct);
        return CreatedAtAction(nameof(Get), new { doctorId }, new { id });
    }

    /// <summary>Deletes time off. Staff/Admin only.</summary>
    /// <param name="doctorId">Doctor identifier.</param>
    /// <param name="id">Time-off identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>No content.</returns>
    [HttpDelete("time-off/{id:guid}"), Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> DeleteTimeOff(
        [FromRoute] Guid doctorId, [FromRoute] Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteTimeOffCommand(doctorId, id), ct);
        return NoContent();
    }
}
