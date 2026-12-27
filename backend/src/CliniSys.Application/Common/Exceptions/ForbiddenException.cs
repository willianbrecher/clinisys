namespace CliniSys.Application.Common.Exceptions;

/// <summary>Thrown when the user may not perform an action on a specific record. Maps to HTTP 403.</summary>
/// <param name="message">Human-readable description of the restriction.</param>
public class ForbiddenException(string message) : Exception(message);
