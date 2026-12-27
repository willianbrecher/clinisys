using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;
using MimeKit.Utils;

namespace CliniSys.Infrastructure.Email;

internal class SmtpEmailSender : IEmailSender
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly EmailOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(EmailOptions options, ILogger<SmtpEmailSender> logger)
    {
        _options = options; _logger = logger;
    }

    public bool IsConfigured => _options.IsConfigured;

    public async Task<EmailResult> SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        if (!IsConfigured) throw new InvalidOperationException("No mail server is configured.");
        if (!MailboxAddress.TryParse(message.ToAddress, out var to)) return new EmailResult(EmailOutcome.Rejected);

        using var client = new SmtpClient();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Timeout);

        try
        {
            await client.ConnectAsync(_options.Host!, _options.Port, SocketOptions(_options.Security), timeout.Token);
            if (_options.Username is not null)
                await client.AuthenticateAsync(_options.Username, _options.Password ?? string.Empty, timeout.Token);
        }
        catch (Exception ex)
        {
            LogFailure("connect or sign in", ex);
            return new EmailResult(EmailOutcome.TemporaryFailure);
        }

        try
        {
            await client.SendAsync(new SmtpSendRequest(Build(message, to.Address)), timeout.Token);
        }
        catch (SmtpCommandException ex)
        {
            var code = (int)ex.StatusCode;
            LogFailure("send", ex, code);
            return new EmailResult(code < 500 ? EmailOutcome.TemporaryFailure : EmailOutcome.Rejected, code);
        }
        catch (NotSupportedException ex)
        {
            // Thrown before anything is sent, when the server can't handle international addresses.
            LogFailure("send", ex);
            return new EmailResult(EmailOutcome.Rejected);
        }
        catch (Exception ex)
        {
            LogFailure("send", ex);
            return new EmailResult(EmailOutcome.Interrupted);
        }

        try { await client.DisconnectAsync(quit: true, timeout.Token); }
        catch (Exception ex) { LogFailure("disconnect", ex); }
        return new EmailResult(EmailOutcome.Accepted);
    }

    private MimeMessage Build(EmailMessage message, string toAddress)
    {
        var mime = new MimeMessage
        {
            Subject = message.Subject,
            Body = new TextPart("plain") { Text = message.Body },
            // The default ID reveals the name of the machine.
            MessageId = MimeUtils.GenerateMessageId(_options.FromAddress!.Split('@')[^1])
        };
        mime.From.Add(new MailboxAddress(message.FromName, _options.FromAddress));
        mime.To.Add(new MailboxAddress(message.ToName, toAddress));
        mime.Headers.Add("Auto-Submitted", "auto-generated");
        return mime;
    }

    private static SecureSocketOptions SocketOptions(EmailSecurity security) => security switch
    {
        EmailSecurity.None     => SecureSocketOptions.None,
        EmailSecurity.StartTls => SecureSocketOptions.StartTls,
        _                      => SecureSocketOptions.SslOnConnect
    };

    // Only the type, because the server's reply often repeats the patient's address.
    private void LogFailure(string step, Exception ex, int? statusCode = null) =>
        _logger.LogWarning("Mail server failed to {Step}: {Error} {StatusCode}", step, ex.GetType().Name, statusCode);
}
