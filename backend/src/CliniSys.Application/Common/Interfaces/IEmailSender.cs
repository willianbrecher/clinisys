using CliniSys.Application.Common.Models;

namespace CliniSys.Application.Common.Interfaces;

/// <summary>Sends emails through the configured mail server.</summary>
public interface IEmailSender
{
    /// <summary>Whether a mail server is configured.</summary>
    bool IsConfigured { get; }

    /// <summary>Sends a plain-text email. Delivery problems are returned, not thrown.</summary>
    /// <param name="message">Email to send.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<EmailResult> SendAsync(EmailMessage message, CancellationToken ct = default);
}
