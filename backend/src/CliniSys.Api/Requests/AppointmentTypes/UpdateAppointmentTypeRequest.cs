using System.Text.Json.Serialization;

namespace CliniSys.Api.Requests.AppointmentTypes;

/// <summary>HTTP body for PUT /api/appointment-types/{id}.</summary>
/// <param name="Name">Unique name, ignoring case and outer spaces.</param>
/// <param name="DefaultDurationMinutes">Duration suggested when booking, in minutes.</param>
/// <param name="Color">Color in #RRGGBB format.</param>
/// <param name="IsActive">Whether it can be assigned to appointments. Required, so leaving it out cannot deactivate the type.</param>
public record UpdateAppointmentTypeRequest(
    string Name, int DefaultDurationMinutes, string Color, [property: JsonRequired] bool IsActive);
