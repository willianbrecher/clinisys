using CliniSys.Application.Commands.Reminders.SendDueReminders;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Common.Models;
using CliniSys.Application.Common.Reminders;
using CliniSys.Application.Common.Scheduling;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace CliniSys.Application.Tests.Reminders;

[TestFixture]
public class SendDueRemindersCommandHandlerTests
{
    // 09:00 in São Paulo.
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTime LocalNow = new(2027, 1, 4, 9, 0, 0);
    private static readonly DateTime BookedEarly = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    private Domain.Entities.ClinicSettings _clinic = null!;
    private IAppointmentReminderRepository _reminders = null!;
    private IEmailSender _email = null!;
    private RecordingLogger _logger = null!;
    private AppointmentReminder? _added;
    private SendDueRemindersCommandHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _clinic = Builders.ClinicSettings();
        _clinic.Name = "Clínica Exemplo";
        _clinic.RemindersEnabled = true;
        var settings = Substitute.For<IClinicSettingsRepository>();
        settings.GetSingletonAsync(Arg.Any<CancellationToken>()).Returns(_clinic);
        _reminders = Substitute.For<IAppointmentReminderRepository>();
        _reminders.GetDueAsync(default, default, default, default, default).ReturnsForAnyArgs([]);
        _added = null;
        _reminders.TryAddAsync(Arg.Do<AppointmentReminder>(r => _added = r), Arg.Any<CancellationToken>()).Returns(true);
        _reminders.TryStartRetryAsync(Arg.Any<ReminderRetry>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(true);
        _email = Substitute.For<IEmailSender>();
        _email.IsConfigured.Returns(true);
        GivenResult(EmailOutcome.Accepted);
        _logger = new RecordingLogger();
        var time = new FixedTimeProvider(Now);
        _sut = new SendDueRemindersCommandHandler(
            _reminders, settings, new ClinicClock(settings, time), _email, time, _logger);
    }

    [Test]
    public async Task RemindersOff_DoesNothing()
    {
        _clinic.RemindersEnabled = false;

        await Handle();

        _reminders.ReceivedCalls().Should().BeEmpty();
    }

    [Test]
    public async Task NoMailServer_LeavesRemindersPending()
    {
        _email.IsConfigured.Returns(false);
        GivenDue(Appointment());

        await Handle();

        _added.Should().BeNull();
        await ShouldNotSend();
    }

    [TestCase("America/Sao_Paulo", 9)]
    [TestCase("Asia/Tokyo", 21)]
    public async Task AsksForDueRemindersInClinicTime(string timeZone, int localHour)
    {
        _clinic.TimeZoneId = timeZone;

        await Handle();

        await _reminders.Received(1).FailInterruptedAsync(
            Now.UtcDateTime.AddMinutes(-10), Now.UtcDateTime, Arg.Any<CancellationToken>());
        await _reminders.Received(1).GetDueAsync(
            new DateTime(2027, 1, 4, localHour, 0, 0), 24, Now.UtcDateTime, 100, Arg.Any<CancellationToken>());
    }

    [TestCase(AppointmentStatus.Scheduled)]
    [TestCase(AppointmentStatus.Confirmed)]
    public async Task DueReminder_IsClaimedBeforeSendingAndThenFinished(AppointmentStatus status)
    {
        var appointment = Appointment();
        appointment.Status = status;
        GivenDue(appointment);
        ReminderStatus? statusWhenSending = null;
        _email.When(e => e.SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>()))
            .Do(_ => statusWhenSending = _added?.Status);

        await Handle();

        statusWhenSending.Should().Be(ReminderStatus.Sending);
        _added.Should().BeEquivalentTo(new
        {
            AppointmentId = appointment.Id, appointment.ScheduledAt, Attempts = 1, UpdatedAt = Now.UtcDateTime
        });
        await _email.Received(1).SendAsync(
            Arg.Is<EmailMessage>(m => m.ToAddress == "ana@example.com"), Arg.Any<CancellationToken>());
        await ShouldFinish(_added!.Id, ReminderStatus.Sent, null);
    }

    [Test]
    public async Task ReminderClaimedByAnotherInstance_IsNotSent()
    {
        GivenDue(Appointment());
        _reminders.TryAddAsync(Arg.Any<AppointmentReminder>(), Arg.Any<CancellationToken>()).Returns(false);

        await Handle();

        await ShouldNotSend();
    }

    private static IEnumerable<TestCaseData> NoLongerDue()
    {
        yield return new TestCaseData((Action<Appointment>)(a => a.Status = AppointmentStatus.Cancelled));
        yield return new TestCaseData((Action<Appointment>)(a => a.Status = AppointmentStatus.Completed));
        yield return new TestCaseData((Action<Appointment>)(a => a.Status = AppointmentStatus.NoShow));
        yield return new TestCaseData((Action<Appointment>)(a => a.StartsAt = LocalNow));
        yield return new TestCaseData((Action<Appointment>)(a => a.StartsAt = LocalNow.AddHours(25)));
    }

    [TestCaseSource(nameof(NoLongerDue))]
    public async Task AppointmentChangedSinceTheQuery_IsIgnored(Action<Appointment> change)
    {
        var appointment = Appointment();
        change(appointment);
        GivenDue(appointment);

        await Handle();

        _added.Should().BeNull();
        await ShouldNotSend();
    }

    private static IEnumerable<TestCaseData> Skips()
    {
        yield return new TestCaseData((Action<Appointment>)(a => a.Patient.IsActive = false), ReminderReason.InactivePatient);
        yield return new TestCaseData((Action<Appointment>)(a => a.Patient.ReceivesReminders = false), ReminderReason.OptedOut);
        yield return new TestCaseData((Action<Appointment>)(a => a.Patient.Email = null), ReminderReason.NoEmail);
        yield return new TestCaseData((Action<Appointment>)(a => a.Patient.Email = ""), ReminderReason.NoEmail);
    }

    [TestCaseSource(nameof(Skips))]
    public async Task PatientWhoCannotBeReminded_IsSkipped(Action<Appointment> change, ReminderReason reason)
    {
        var appointment = Appointment();
        change(appointment);
        GivenDue(appointment);

        await Handle();

        _added.Should().BeEquivalentTo(new { Status = ReminderStatus.Skipped, Reason = reason, Attempts = 0 });
        await ShouldNotSend();
    }

    // The appointment is at 08:00 on the 5th, so its reminder is due at 08:00 on the 4th.
    [TestCase("America/Sao_Paulo", "2027-01-04T11:00:00Z", false)]
    [TestCase("America/Sao_Paulo", "2027-01-04T11:00:01Z", true)]
    [TestCase("Asia/Tokyo", "2027-01-03T23:00:00Z", false)]
    [TestCase("Asia/Tokyo", "2027-01-03T23:00:01Z", true)]
    public async Task BookedAfterTheReminderWasDue_IsSkipped(string timeZone, string scheduledAt, bool skipped)
    {
        _clinic.TimeZoneId = timeZone;
        var appointment = Appointment();
        appointment.StartsAt = new DateTime(2027, 1, 5, 8, 0, 0, DateTimeKind.Utc);
        appointment.ScheduledAt = DateTimeOffset.Parse(scheduledAt).UtcDateTime;
        GivenDue(appointment);

        await Handle();

        _added!.Reason.Should().Be(skipped ? ReminderReason.BookedTooLate : null);
        await _email.Received(skipped ? 0 : 1).SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>());
    }

    [TestCase(EmailOutcome.TemporaryFailure, 0, ReminderStatus.Retrying, ReminderReason.MailServer)]
    [TestCase(EmailOutcome.TemporaryFailure, 1, ReminderStatus.Retrying, ReminderReason.MailServer)]
    [TestCase(EmailOutcome.TemporaryFailure, 2, ReminderStatus.Failed, ReminderReason.MailServer)]
    [TestCase(EmailOutcome.Rejected, 0, ReminderStatus.Failed, ReminderReason.Rejected)]
    [TestCase(EmailOutcome.Interrupted, 0, ReminderStatus.Failed, ReminderReason.Interrupted)]
    [TestCase(EmailOutcome.Accepted, 2, ReminderStatus.Sent, null)]
    public async Task Result_IsRecorded(
        EmailOutcome outcome, int earlierAttempts, ReminderStatus status, ReminderReason? reason)
    {
        var appointment = Appointment();
        var retry = earlierAttempts == 0 ? null : Retry(appointment, earlierAttempts);
        GivenDue(appointment, retry);
        GivenResult(outcome);

        await Handle();

        await ShouldFinish(retry?.ReminderId ?? _added!.Id, status, reason);
    }

    [Test]
    public async Task RetryTakenByAnotherInstance_IsNotSent()
    {
        var appointment = Appointment();
        GivenDue(appointment, Retry(appointment));
        _reminders.TryStartRetryAsync(Arg.Any<ReminderRetry>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(false);

        await Handle();

        await ShouldNotSend();
    }

    private static IEnumerable<TestCaseData> RetryClosings()
    {
        yield return new TestCaseData((Action<Appointment>)(a => a.Status = AppointmentStatus.Cancelled), null);
        yield return new TestCaseData((Action<Appointment>)(a => a.StartsAt = LocalNow), null);
        yield return new TestCaseData((Action<Appointment>)(a => a.ScheduledAt = Now.UtcDateTime), null);
        yield return new TestCaseData((Action<Appointment>)(a => a.Patient.ReceivesReminders = false), ReminderReason.OptedOut);
    }

    [TestCaseSource(nameof(RetryClosings))]
    public async Task RetryNoLongerNeeded_IsClosed(Action<Appointment> change, ReminderReason? skipReason)
    {
        var appointment = Appointment();
        var retry = Retry(appointment);
        change(appointment);
        GivenDue(appointment, retry);

        await Handle();

        await _reminders.Received(1).TryCloseRetryAsync(retry, skipReason, Now.UtcDateTime, Arg.Any<CancellationToken>());
        await ShouldNotSend();
    }

    [Test]
    public async Task ErrorInOneReminder_DoesNotStopTheOthers()
    {
        Appointment first = Appointment(), second = Appointment();
        GivenDue(second);
        _reminders.GetDueAsync(default, default, default, default, default)
            .ReturnsForAnyArgs([new DueReminder(first.Id), new DueReminder(second.Id)]);
        _reminders.GetAppointmentAsync(first.Id, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());

        await Handle();

        _added!.AppointmentId.Should().Be(second.Id);
        await ShouldFinish(_added.Id, ReminderStatus.Sent, null);
    }

    [Test]
    public async Task ShutdownDuringASend_StillRecordsTheResult()
    {
        GivenDue(Appointment());
        using var stopping = new CancellationTokenSource();
        _email.When(e => e.SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>()))
            .Do(_ => stopping.Cancel());

        await _sut.Handle(new SendDueRemindersCommand(), stopping.Token);

        await _reminders.Received(1).FinishAsync(
            _added!.Id, ReminderStatus.Sent, null, Now.UtcDateTime, CancellationToken.None);
    }

    [Test]
    public async Task Logs_ContainNoPatientData()
    {
        GivenDue(Appointment());
        GivenResult(EmailOutcome.Rejected, 550);

        await Handle();

        _logger.Messages.Should().ContainSingle().Which.Should()
            .Contain(_added!.AppointmentId.ToString()).And.Contain("550")
            .And.NotContain("Ana").And.NotContain("example.com");
    }

    private static Appointment Appointment()
    {
        var appointment = Builders.Appointment(startsAt: LocalNow.AddHours(23));
        appointment.ScheduledAt = BookedEarly;
        appointment.Patient = Builders.Patient();
        appointment.Doctor = Builders.Doctor();
        return appointment;
    }

    private static ReminderRetry Retry(Appointment appointment, int attempts = 1) =>
        new(Guid.NewGuid(), appointment.ScheduledAt, attempts);

    private void GivenDue(Appointment appointment, ReminderRetry? retry = null)
    {
        _reminders.GetDueAsync(default, default, default, default, default)
            .ReturnsForAnyArgs([new DueReminder(appointment.Id, retry)]);
        _reminders.GetAppointmentAsync(appointment.Id, Arg.Any<CancellationToken>()).Returns(appointment);
    }

    private void GivenResult(EmailOutcome outcome, int? statusCode = null) =>
        _email.SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>())
            .Returns(new EmailResult(outcome, statusCode));

    private Task Handle() => _sut.Handle(new SendDueRemindersCommand(), CancellationToken.None);

    private Task ShouldNotSend() =>
        _email.DidNotReceive().SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>());

    private Task ShouldFinish(Guid id, ReminderStatus status, ReminderReason? reason) =>
        _reminders.Received(1).FinishAsync(id, status, reason, Now.UtcDateTime, Arg.Any<CancellationToken>());

    private sealed class RecordingLogger : ILogger<SendDueRemindersCommandHandler>
    {
        public List<string> Messages { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Messages.Add(formatter(state, exception));
    }
}
