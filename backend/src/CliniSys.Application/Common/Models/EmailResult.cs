namespace CliniSys.Application.Common.Models;

/// <summary>Result of an attempt to send an email.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="StatusCode">SMTP status code, when the server refused the message.</param>
public record EmailResult(EmailOutcome Outcome, int? StatusCode = null);

/// <summary>What happened to an email.</summary>
public enum EmailOutcome
{
    /// <summary>The mail server accepted the message.</summary>
    Accepted,
    /// <summary>The message was not sent, and trying again may work.</summary>
    TemporaryFailure,
    /// <summary>The message was refused for good.</summary>
    Rejected,
    /// <summary>The send stopped halfway, so the message may have been accepted.</summary>
    Interrupted
}
