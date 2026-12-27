using CliniSys.Application.Common.Reminders;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using FluentAssertions;

namespace CliniSys.Application.Tests.Reminders;

[TestFixture]
public class ReminderMessageBuilderTests
{
    private Domain.Entities.ClinicSettings _clinic = null!;
    private Appointment _appointment = null!;

    [SetUp]
    public void SetUp()
    {
        _clinic = Builders.ClinicSettings();
        _clinic.Name = "Clínica Exemplo";
        _clinic.Address = "Rua das Flores, 100";
        _clinic.Phone = "(11) 5555-0100";
        _appointment = Builders.Appointment(startsAt: new DateTime(2027, 1, 5, 14, 30, 0, DateTimeKind.Utc));
        _appointment.Patient = Builders.Patient();
        _appointment.Doctor = Builders.Doctor();
        _appointment.AppointmentType = Builders.AppointmentType();
        _appointment.Notes = "Private notes";
    }

    [Test]
    public void Build_WritesTheWholeMessage()
    {
        var message = ReminderMessageBuilder.Build(_clinic, _appointment, "ana@example.com");

        message.FromName.Should().Be("Clínica Exemplo");
        message.ToName.Should().Be("Ana Lima");
        message.ToAddress.Should().Be("ana@example.com");
        message.Subject.Should().Be("Lembrete de consulta — Clínica Exemplo");
        message.Body.Should().Be("""
            Olá, Ana Lima.

            Lembramos que você tem uma consulta marcada:

            Data: terça-feira, 5 de janeiro de 2027
            Horário: 14:30
            Profissional: Dr. Bruno Reis

            Clínica Exemplo
            Rua das Flores, 100
            (11) 5555-0100

            Para remarcar, cancelar ou deixar de receber lembretes, entre em contato com a clínica.
            Este é um e-mail automático.

            """);
    }

    [TestCase("en-US", "Appointment reminder", "Date: Tuesday, January 5, 2027", "Time: 2:30 PM")]
    [TestCase("es-ES", "Recordatorio de cita", "Fecha: martes, 5 de enero de 2027", "Hora: 14:30")]
    public void Build_UsesTheClinicLanguage(string language, string subject, string date, string time)
    {
        _clinic.ReminderLanguage = language;

        var message = ReminderMessageBuilder.Build(_clinic, _appointment, "ana@example.com");

        message.Subject.Should().StartWith(subject);
        message.Body.Split('\n').Should().Contain([date, time]);
    }

    [Test]
    public void Build_LeavesOutEmptyLines()
    {
        _clinic.Address = "";
        _clinic.Phone = "";

        ReminderMessageBuilder.Build(_clinic, _appointment, "ana@example.com")
            .Body.Should().Contain("Reis\n\nClínica Exemplo\n\nPara");
    }

    [Test]
    public void Build_NeverRevealsHealthInformation()
    {
        var message = ReminderMessageBuilder.Build(_clinic, _appointment, "ana@example.com");

        (message.Subject + message.Body).Should()
            .NotContain(_appointment.AppointmentType!.Name).And.NotContain(_appointment.Doctor.Specialty)
            .And.NotContain(_appointment.Notes).And.NotContain(_appointment.Patient.Notes);
    }

    [Test]
    public void Build_KeepsBracesInNames()
    {
        _clinic.Name = "Clinic {0} {";
        _appointment.Patient.FullName = "Ana {1}";

        var message = ReminderMessageBuilder.Build(_clinic, _appointment, "ana@example.com");

        message.Subject.Should().EndWith("Clinic {0} {");
        message.Body.Should().Contain("Ana {1}");
    }
}
