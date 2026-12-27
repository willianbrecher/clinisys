using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Models;
using CliniSys.Application.Common.Reminders;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CliniSys.Application.Commands.Reminders.SendDueReminders;

/// <summary>Handler for <see cref="SendDueRemindersCommand"/>.</summary>
public class SendDueRemindersCommandHandler : ICommandHandler<SendDueRemindersCommand, Unit>
{
    private const int MaxPerPass = 100;
    private static readonly TimeSpan InterruptedAfter = TimeSpan.FromMinutes(10);

    private readonly IAppointmentReminderRepository _reminders;
    private readonly IClinicSettingsRepository _settings;
    private readonly IClinicClock _clock;
    private readonly IEmailSender _email;
    private readonly TimeProvider _time;
    private readonly ILogger<SendDueRemindersCommandHandler> _logger;

    /// <summary>Initialises the handler.</summary>
    /// <param name="reminders">Reminder repository.</param>
    /// <param name="settings">Clinic settings repository.</param>
    /// <param name="clock">Clinic clock.</param>
    /// <param name="email">Email sender.</param>
    /// <param name="time">Source of the current instant.</param>
    /// <param name="logger">Logger.</param>
    public SendDueRemindersCommandHandler(
        IAppointmentReminderRepository reminders, IClinicSettingsRepository settings, IClinicClock clock,
        IEmailSender email, TimeProvider time, ILogger<SendDueRemindersCommandHandler> logger)
    {
        _reminders = reminders; _settings = settings; _clock = clock;
        _email = email; _time = time; _logger = logger;
    }

    private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

    /// <summary>Closes interrupted reminders, then sends or skips each one that is due.</summary>
    /// <param name="request">The command.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see cref="Unit.Value"/>.</returns>
    public async Task<Unit> Handle(SendDueRemindersCommand request, CancellationToken cancellationToken)
    {
        var clinic = await _settings.GetSingletonAsync(cancellationToken);
        if (!clinic.RemindersEnabled) return Unit.Value;

        var interrupted = await _reminders.FailInterruptedAsync(UtcNow - InterruptedAfter, UtcNow, cancellationToken);
        if (interrupted > 0) _logger.LogWarning("{Count} reminders were interrupted while being sent.", interrupted);

        if (!_email.IsConfigured)
        {
            _logger.LogWarning("Reminders are on, but no mail server is configured.");
            return Unit.Value;
        }

        var due = await _reminders.GetDueAsync(
            await _clock.GetLocalNowAsync(cancellationToken), clinic.ReminderHoursBefore, UtcNow,
            MaxPerPass, cancellationToken);
        foreach (var item in due)
        {
            try
            {
                await ProcessAsync(clinic, item, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Processing the reminder of appointment {AppointmentId} failed.", item.AppointmentId);
            }
        }
        return Unit.Value;
    }

    private async Task ProcessAsync(Domain.Entities.ClinicSettings clinic, DueReminder due, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        // Read again because sending the previous reminders may have taken minutes.
        var appointment = await _reminders.GetAppointmentAsync(due.AppointmentId, ct);
        var now = await _clock.GetLocalNowAsync(ct);
        var active = appointment is { Status: AppointmentStatus.Scheduled or AppointmentStatus.Confirmed }
            && appointment.StartsAt > now;

        if (due.Retry is { } retry)
        {
            if (!active || appointment!.ScheduledAt != retry.ScheduledAt)
            {
                await _reminders.TryCloseRetryAsync(retry, null, UtcNow, ct);
                return;
            }
            if (PatientSkipReason(appointment.Patient) is { } reason)
            {
                await _reminders.TryCloseRetryAsync(retry, reason, UtcNow, ct);
                return;
            }
            var message = ReminderMessageBuilder.Build(clinic, appointment, appointment.Patient.Email!);
            if (await _reminders.TryStartRetryAsync(retry, UtcNow, ct))
                await SendAsync(message, appointment.Id, retry.ReminderId, retry.Attempts + 1, ct);
            return;
        }

        if (!active || appointment!.StartsAt > now.AddHours(clinic.ReminderHoursBefore)) return;

        var reminder = new AppointmentReminder
        {
            Id = Guid.NewGuid(), AppointmentId = appointment.Id,
            ScheduledAt = appointment.ScheduledAt, UpdatedAt = UtcNow
        };
        var skipReason = BookedTooLate(clinic, appointment)
            ? ReminderReason.BookedTooLate : PatientSkipReason(appointment.Patient);
        if (skipReason is not null)
        {
            reminder.Status = ReminderStatus.Skipped;
            reminder.Reason = skipReason;
            if (await _reminders.TryAddAsync(reminder, ct))
                _logger.LogInformation("Reminder of appointment {AppointmentId} skipped: {Reason}.",
                    appointment.Id, skipReason);
            return;
        }

        var email = ReminderMessageBuilder.Build(clinic, appointment, appointment.Patient.Email!);
        reminder.Status = ReminderStatus.Sending;
        reminder.Attempts = 1;
        if (await _reminders.TryAddAsync(reminder, ct))
            await SendAsync(email, appointment.Id, reminder.Id, reminder.Attempts, ct);
    }

    private async Task SendAsync(
        EmailMessage message, Guid appointmentId, Guid reminderId, int attempt, CancellationToken ct)
    {
        var result = await _email.SendAsync(message, ct);
        (ReminderStatus Status, ReminderReason? Reason) outcome = result.Outcome switch
        {
            EmailOutcome.Accepted => (ReminderStatus.Sent, null),
            EmailOutcome.Rejected => (ReminderStatus.Failed, ReminderReason.Rejected),
            EmailOutcome.TemporaryFailure when attempt < ReminderRetryPolicy.MaxAttempts =>
                (ReminderStatus.Retrying, ReminderReason.MailServer),
            EmailOutcome.TemporaryFailure => (ReminderStatus.Failed, ReminderReason.MailServer),
            _ => (ReminderStatus.Failed, ReminderReason.Interrupted)
        };
        // Not cancellable, so a shutdown doesn't lose the result of a message that went out.
        await _reminders.FinishAsync(reminderId, outcome.Status, outcome.Reason, UtcNow, CancellationToken.None);
        _logger.LogInformation("Reminder of appointment {AppointmentId}: {Status} {Reason} {StatusCode}",
            appointmentId, outcome.Status, outcome.Reason, result.StatusCode);
    }

    private static bool BookedTooLate(Domain.Entities.ClinicSettings clinic, Appointment appointment)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(clinic.TimeZoneId);
        var bookedAt = TimeZoneInfo.ConvertTimeFromUtc(appointment.ScheduledAt, zone);
        return bookedAt > appointment.StartsAt.AddHours(-clinic.ReminderHoursBefore);
    }

    private static ReminderReason? PatientSkipReason(Patient patient) => patient switch
    {
        { IsActive: false } => ReminderReason.InactivePatient,
        { ReceivesReminders: false } => ReminderReason.OptedOut,
        _ when string.IsNullOrWhiteSpace(patient.Email) => ReminderReason.NoEmail,
        _ => null
    };
}
