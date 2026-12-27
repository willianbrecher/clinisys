using Microsoft.Extensions.Configuration;
using MimeKit;

namespace CliniSys.Infrastructure.Email;

internal enum EmailSecurity { None, StartTls, Tls }

internal record EmailOptions(
    string? Host, int Port, EmailSecurity Security, string? Username, string? Password, string? FromAddress)
{
    public bool IsConfigured => Host is not null && FromAddress is not null;

    // Read by hand because Docker Compose passes unset variables as empty strings, which the
    // configuration binder rejects for numbers and enums.
    public static EmailOptions Read(IConfiguration configuration)
    {
        string? Get(string key) =>
            configuration[$"Email:{key}"] is { } value && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

        var port = 587;
        if (Get("Port") is { } portText && (!int.TryParse(portText, out port) || port is < 1 or > 65535))
            throw new InvalidOperationException("Email:Port must be a number from 1 to 65535.");

        var security = (Get("Security") ?? "StartTls").ToLowerInvariant() switch
        {
            "none"     => EmailSecurity.None,
            "starttls" => EmailSecurity.StartTls,
            "tls"      => EmailSecurity.Tls,
            _ => throw new InvalidOperationException("Email:Security must be None, StartTls or Tls.")
        };

        var from = Get("FromAddress");
        if (from is not null && (!MailboxAddress.TryParse(from, out var parsed) || parsed.Address != from || !from.Contains('@')))
            throw new InvalidOperationException("Email:FromAddress must be an email address, without a name.");

        return new EmailOptions(Get("Host"), port, security, Get("Username"), configuration["Email:Password"], from);
    }
}
