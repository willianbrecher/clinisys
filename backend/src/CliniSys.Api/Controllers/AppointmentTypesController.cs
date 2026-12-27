using CliniSys.Api.Requests.AppointmentTypes;
using CliniSys.Application.Commands.AppointmentTypes.CreateAppointmentType;
using CliniSys.Application.Commands.AppointmentTypes.UpdateAppointmentType;
using CliniSys.Application.Queries.AppointmentTypes.GetAppointmentTypes;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CliniSys.Api.Controllers;

/// <summary>Endpoints for the clinic's appointment types.</summary>
[ApiController, Route("api/appointment-types"), Authorize]
public class AppointmentTypesController : ControllerBase
{
    private readonly IMediator _mediator;
    /// <summary>Initialises the controller.</summary>
    /// <param name="mediator">MediatR dispatcher.</param>
    public AppointmentTypesController(IMediator mediator) => _mediator = mediator;

    /// <summary>Returns the appointment types ordered by name.</summary>
    /// <param name="includeInactive">Whether to include inactive types.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The appointment types.</returns>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false, CancellationToken ct = default) =>
        Ok(await _mediator.Send(new GetAppointmentTypesQuery(includeInactive), ct));

    /// <summary>Creates an appointment type. Admin only.</summary>
    /// <param name="request">Appointment type data.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>201 with the new type's ID.</returns>
    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateAppointmentTypeRequest request, CancellationToken ct)
    {
        var id = await _mediator.Send(new CreateAppointmentTypeCommand(
            request.Name, request.DefaultDurationMinutes, request.Color), ct);
        return CreatedAtAction(nameof(GetAll), new { }, new { id });
    }

    /// <summary>Replaces an appointment type's details, including whether it is active. Admin only.</summary>
    /// <param name="id">Appointment type identifier.</param>
    /// <param name="request">Updated data.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>No content.</returns>
    [HttpPut("{id:guid}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id, [FromBody] UpdateAppointmentTypeRequest request, CancellationToken ct)
    {
        await _mediator.Send(new UpdateAppointmentTypeCommand(
            id, request.Name, request.DefaultDurationMinutes, request.Color, request.IsActive), ct);
        return NoContent();
    }
}
