using System.Globalization;
using CliniSys.Application.Common.Localization;
using CliniSys.Application.Common.Models;
using CliniSys.Domain.Entities;

namespace CliniSys.Application.Common.Reminders;

/// <summary>Writes the reminder email.</summary>
public static class ReminderMessageBuilder
{
    /// <summary>Writes the reminder of an appointment in the clinic's language.</summary>
    /// <param name="clinic">Clinic settings.</param>
    /// <param name="appointment">Appointment with its patient and doctor.</param>
    /// <param name="toAddress">Recipient address.</param>
    public static EmailMessage Build(ClinicSettings clinic, Appointment appointment, string toAddress)
    {
        var texts = LocaleMessages.Load(clinic.ReminderLanguage);
        var culture = CultureInfo.GetCultureInfo(clinic.ReminderLanguage);
        // Not string.Format, because names may contain braces.
        string Text(string key, string value = "") => texts[$"reminder.{key}"].Replace("{0}", value);

        string[] clinicLines = [clinic.Name, clinic.Address, clinic.Phone];
        string[] lines =
        [
            Text("greeting", appointment.Patient.FullName),
            "",
            Text("intro"),
            "",
            Text("date", appointment.StartsAt.ToString("D", culture)),
            // Newer ICU versions separate AM/PM with a narrow space that some mail readers can't show.
            Text("time", appointment.StartsAt.ToString("t", culture).Replace('\u202F', ' ')),
            Text("doctor", appointment.Doctor.User.FullName),
            "",
            .. clinicLines.Where(line => line.Length > 0),
            "",
            Text("contact"),
            Text("automatic")
        ];
        return new EmailMessage(clinic.Name, appointment.Patient.FullName, toAddress,
            Text("subject", clinic.Name), string.Join('\n', lines) + "\n");
    }
}
