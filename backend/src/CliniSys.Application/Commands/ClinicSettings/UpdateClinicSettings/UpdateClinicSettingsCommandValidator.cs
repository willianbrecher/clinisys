using FluentValidation;

namespace CliniSys.Application.Commands.ClinicSettings.UpdateClinicSettings;

/// <summary>Validates <see cref="UpdateClinicSettingsCommand"/>.</summary>
public class UpdateClinicSettingsCommandValidator : AbstractValidator<UpdateClinicSettingsCommand>
{
    private const string SingleLineMessage = "{PropertyName} must be a single line of text.";

    /// <summary>Defines validation rules.</summary>
    public UpdateClinicSettingsCommandValidator()
    {
        RuleFor(x => x.OpenTime).NotEmpty().Matches(@"^\d{2}:\d{2}$").WithMessage("OpenTime must be HH:mm.");
        RuleFor(x => x.CloseTime).NotEmpty().Matches(@"^\d{2}:\d{2}$").WithMessage("CloseTime must be HH:mm.");
        RuleFor(x => x.OpenDays).NotEmpty().Matches(@"^[0-6](,[0-6])*$").WithMessage("OpenDays must be comma-separated 0–6.");
        RuleFor(x => x.LogoBase64).Must(IsValidImage).When(x => x.LogoBase64 is not null)
            .WithMessage("LogoBase64 must be a valid base64 image data URI (max 512 KB).");
        RuleFor(x => x.TimeZoneId)
            .Must(id => TimeZoneInfo.TryFindSystemTimeZoneById(id!, out var zone) && zone.HasIanaId)
            .When(x => x.TimeZoneId is not null)
            .WithMessage("TimeZoneId must be a valid IANA time zone.");
        RuleFor(x => x.Name).MaximumLength(200).Must(BeSingleLine).WithMessage(SingleLineMessage);
        RuleFor(x => x.Address).MaximumLength(300).Must(BeSingleLine).WithMessage(SingleLineMessage);
        RuleFor(x => x.Phone).MaximumLength(30).Must(BeSingleLine).WithMessage(SingleLineMessage);
        RuleFor(x => x.ReminderHoursBefore).InclusiveBetween(1, 168);
        RuleFor(x => x.ReminderLanguage).Must(l => l is null or "en-US" or "pt-BR" or "es-ES")
            .WithMessage("ReminderLanguage must be one of: en-US, pt-BR, es-ES.");
    }

    private static bool BeSingleLine(string? v) => v is null || !v.Any(char.IsControl);

    private static bool IsValidImage(string? v)
    {
        if (v is null || !v.StartsWith("data:image/")) return false;
        var i = v.IndexOf(',');
        return i >= 0 && (v[(i + 1)..].Length * 3 / 4) <= 512 * 1024;
    }
}
