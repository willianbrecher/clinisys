using CliniSys.Api.Extensions;
using CliniSys.Application.Queries.Reports.GetAppointmentReport;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CliniSys.Api.Controllers;

/// <summary>Endpoints for reports.</summary>
[ApiController, Route("api/reports"), Authorize]
public class ReportsController : ControllerBase
{
    private readonly IMediator _mediator;
    /// <summary>Initialises the controller.</summary>
    /// <param name="mediator">MediatR dispatcher.</param>
    public ReportsController(IMediator mediator) => _mediator = mediator;

    /// <summary>Returns no-show, cancellation and occupancy figures. Doctors only see their own.</summary>
    /// <param name="from">First date of the period.</param>
    /// <param name="to">Last date of the period, included. Yesterday at the latest.</param>
    /// <param name="doctorId">Optional doctor filter for Admin and Staff.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The report.</returns>
    [HttpGet("appointments")]
    public async Task<IActionResult> GetAppointments(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] Guid? doctorId, CancellationToken ct) =>
        User.TryGetActingDoctorId(out var actingDoctorId)
            ? Ok(await _mediator.Send(new GetAppointmentReportQuery(from, to, actingDoctorId ?? doctorId), ct))
            : Forbid();
}
