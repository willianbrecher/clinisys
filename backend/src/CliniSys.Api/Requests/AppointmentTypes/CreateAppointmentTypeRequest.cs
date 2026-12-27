namespace CliniSys.Api.Requests.AppointmentTypes;

/// <summary>HTTP body for POST /api/appointment-types.</summary>
/// <param name="Name">Unique name, ignoring case and outer spaces.</param>
/// <param name="DefaultDurationMinutes">Duration suggested when booking, in minutes.</param>
/// <param name="Color">Color in #RRGGBB format.</param>
public record CreateAppointmentTypeRequest(
    string Name, int DefaultDurationMinutes, string Color);
