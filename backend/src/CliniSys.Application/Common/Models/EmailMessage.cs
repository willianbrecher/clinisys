namespace CliniSys.Application.Common.Models;

/// <summary>A plain-text email.</summary>
/// <param name="FromName">Name shown as the sender.</param>
/// <param name="ToName">Recipient name.</param>
/// <param name="ToAddress">Recipient address.</param>
/// <param name="Subject">Subject.</param>
/// <param name="Body">Text of the message.</param>
public record EmailMessage(string FromName, string ToName, string ToAddress, string Subject, string Body);
