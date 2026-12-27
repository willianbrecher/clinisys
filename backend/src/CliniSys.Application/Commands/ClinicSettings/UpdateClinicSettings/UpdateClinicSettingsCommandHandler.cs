using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using MediatR;

namespace CliniSys.Application.Commands.ClinicSettings.UpdateClinicSettings;

/// <summary>Handler for <see cref="UpdateClinicSettingsCommand"/>.</summary>
public class UpdateClinicSettingsCommandHandler : ICommandHandler<UpdateClinicSettingsCommand, Unit>
{
    private readonly IClinicSettingsRepository _repo;
    private readonly IEmailSender _email;
    /// <summary>Initialises the handler.</summary>
    /// <param name="repo">Clinic settings repository.</param>
    /// <param name="email">Email sender.</param>
    public UpdateClinicSettingsCommandHandler(IClinicSettingsRepository repo, IEmailSender email)
    {
        _repo = repo; _email = email;
    }

    /// <summary>Updates the singleton clinic settings row.</summary>
    /// <param name="request">Update data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see cref="Unit.Value"/>.</returns>
    public async Task<Unit> Handle(UpdateClinicSettingsCommand request, CancellationToken cancellationToken)
    {
        var s = await _repo.GetSingletonAsync(cancellationToken);
        var name = request.Name?.Trim() ?? s.Name;
        var remindersEnabled = request.RemindersEnabled ?? s.RemindersEnabled;
        if (remindersEnabled && name.Length == 0)
            throw new ConflictException("Enter the clinic name to send reminders.");
        // Checked only here, so losing the configuration later doesn't block the other settings.
        if (remindersEnabled && !s.RemindersEnabled && !_email.IsConfigured)
            throw new ConflictException("Reminders can't be turned on because no mail server is configured.");

        s.OpenTime   = TimeOnly.Parse(request.OpenTime);
        s.CloseTime  = TimeOnly.Parse(request.CloseTime);
        s.OpenDays   = request.OpenDays;
        s.LogoBase64 = request.LogoBase64;
        if (request.TimeZoneId is not null) s.TimeZoneId = request.TimeZoneId;
        s.Name                = name;
        s.Address             = request.Address?.Trim() ?? s.Address;
        s.Phone               = request.Phone?.Trim() ?? s.Phone;
        s.RemindersEnabled    = remindersEnabled;
        s.ReminderHoursBefore = request.ReminderHoursBefore ?? s.ReminderHoursBefore;
        s.ReminderLanguage    = request.ReminderLanguage ?? s.ReminderLanguage;
        _repo.Update(s);
        await _repo.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
