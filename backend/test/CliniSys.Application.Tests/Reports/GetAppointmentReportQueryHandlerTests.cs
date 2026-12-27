using CliniSys.Application.Common.Exceptions;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Interfaces.Repositories;
using CliniSys.Application.Queries.Reports.GetAppointmentReport;
using CliniSys.Application.Tests.TestSupport;
using CliniSys.Domain.Entities;
using CliniSys.Domain.Enums;
using FluentAssertions;
using FluentValidation;
using NSubstitute;
using static CliniSys.Domain.Enums.AppointmentStatus;

namespace CliniSys.Application.Tests.Reports;

[TestFixture]
public class GetAppointmentReportQueryHandlerTests
{
    private static readonly DateOnly Monday = new(2099, 6, 1);
    private static readonly DateOnly Sunday = Monday.AddDays(6);
    private static readonly DateTime LongAgo = new(2098, 1, 1);

    private readonly List<ReportDoctor> _doctors = [];
    private readonly List<ReportAppointment> _appointments = [];
    private readonly List<DoctorTimeOff> _timeOff = [];
    private IReportRepository _reports = null!;
    private IClinicClock _clock = null!;
    private GetAppointmentReportQueryHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _doctors.Clear();
        _appointments.Clear();
        _timeOff.Clear();
        _reports = Substitute.For<IReportRepository>();
        _reports.GetDoctorsAsync(default, default).ReturnsForAnyArgs(_doctors);
        _reports.GetAppointmentsAsync(default, default, default, default).ReturnsForAnyArgs(_appointments);
        _reports.GetWorkingPeriodsAsync(default, default).ReturnsForAnyArgs([]);
        _reports.GetTimeOffAsync(default, default, default, default).ReturnsForAnyArgs(_timeOff);
        _reports.GetUnresolvedAsync(default, default, default, default, default).ReturnsForAnyArgs([]);
        var settings = Substitute.For<IClinicSettingsRepository>();
        settings.GetSingletonAsync(Arg.Any<CancellationToken>()).Returns(Builders.ClinicSettings());
        _clock = Substitute.For<IClinicClock>();
        GivenClinicNow(Sunday.AddDays(1).ToDateTime(new TimeOnly(0, 0)));
        _sut = new GetAppointmentReportQueryHandler(
            _reports, Substitute.For<IAppointmentReminderRepository>(), settings, _clock);
    }

    [Test]
    public async Task Handle_CalculatesTheRatesOfTheSpecExample()
    {
        var doctor = GivenDoctor();
        Add(doctor, Completed, 40);
        Add(doctor, NoShow, 10);
        Add(doctor, Cancelled, 5);
        Add(doctor, Scheduled);
        Add(doctor, Confirmed);
        Add(doctor, Arrived);

        var totals = (await Report()).Totals;

        (totals.Completed, totals.NoShow, totals.Cancelled, totals.Unresolved).Should().Be((40, 10, 5, 3));
        totals.NoShowRate.Should().Be(0.2);
        totals.CancellationRate.Should().BeApproximately(0.0909, 0.0001);
    }

    [Test]
    public async Task Handle_BooksTimeForEveryStatusExceptCancelled([Values] AppointmentStatus status)
    {
        Add(GivenDoctor(), status);

        var totals = (await Report()).Totals;

        totals.BookedMinutes.Should().Be(status == Cancelled ? 0 : 30);
        totals.AvailableMinutes.Should().Be(3000);
        totals.Occupancy.Should().Be(status == Cancelled ? 0 : 0.01);
        totals.Unresolved.Should().Be(status is Completed or NoShow or Cancelled ? 0 : 1);
    }

    [Test]
    public async Task Handle_WithNothingToDivideBy_LeavesTheRatesEmpty()
    {
        _timeOff.Add(Builders.TimeOff(doctorId: GivenDoctor().Id,
            startsAt: Monday.ToDateTime(TimeOnly.MinValue), endsAt: Sunday.AddDays(1).ToDateTime(TimeOnly.MinValue)));

        var totals = (await Report()).Totals;

        (totals.NoShowRate, totals.CancellationRate, totals.Occupancy).Should().Be((null, null, null));
    }

    [Test]
    public async Task Handle_CalculatesTheClinicRatesFromTheSumsAndNotFromTheDoctorsRates()
    {
        Add(GivenDoctor("Ana"), NoShow);
        Add(GivenDoctor("Bia"), Completed, 9);

        var report = await Report();

        report.Doctors.Select(d => (d.DoctorName, d.Figures.NoShowRate)).Should().Equal(("Ana", 1.0), ("Bia", 0.0));
        report.Totals.NoShowRate.Should().Be(0.1);
        report.Totals.AvailableMinutes.Should().Be(6000);
    }

    [Test]
    public async Task Handle_AddsTimeBookedOutsideTheAvailableHours()
    {
        var doctor = GivenDoctor();
        _appointments.Add(new ReportAppointment(doctor.Id, At(Sunday, 9), 60, Completed));
        _appointments.Add(new ReportAppointment(doctor.Id, At(Monday, 17), 120, Completed));

        var totals = (await Report()).Totals;

        (totals.BookedMinutes, totals.AvailableMinutes).Should().Be((180, 3000 + 60 + 60));
    }

    [Test]
    public async Task Handle_CountsADoctorFromTheirFirstAppointment()
    {
        GivenDoctor(first: At(Monday.AddDays(3), 15));

        (await Report()).Totals.AvailableMinutes.Should().Be(1200);
    }

    [Test]
    public async Task Handle_ListsDoctorsWhoHadStartedByThePeriodOrHaveAppointmentsInIt()
    {
        GivenDoctor("Active");
        GivenDoctor("Never booked", first: null);
        GivenDoctor("Starts later", first: At(Sunday.AddDays(1), 0));
        GivenDoctor("Inactive", active: false);
        Add(GivenDoctor("Inactive with appointments", active: false), Completed, 2);

        var doctors = (await Report()).Doctors;

        doctors.Select(d => (d.DoctorName, d.Figures.AvailableMinutes))
            .Should().Equal(("Active", 3000), ("Inactive with appointments", 60));
    }

    [Test]
    public async Task Handle_FilteredByADoctorWhoNeverHadAppointments_ReturnsThemWithEmptyRates()
    {
        var doctor = GivenDoctor(first: null);

        var figures = (await Report(doctorId: doctor.Id)).Doctors.Single().Figures;

        (figures.AvailableMinutes, figures.Occupancy).Should().Be((0, null));
    }

    [Test]
    public async Task Handle_WithAnUnknownDoctor_ThrowsNotFound()
    {
        var act = () => Report(doctorId: Guid.NewGuid());

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Test]
    public async Task Handle_PassesTheDoctorAndWholeDaysToEveryQuery()
    {
        var doctor = GivenDoctor();
        var (start, end) = (At(Monday, 0), At(Sunday.AddDays(1), 0));

        await Report(doctorId: doctor.Id);

        await _reports.Received(1).GetDoctorsAsync(doctor.Id, Arg.Any<CancellationToken>());
        await _reports.Received(1).GetAppointmentsAsync(start, end, doctor.Id, Arg.Any<CancellationToken>());
        await _reports.Received(1).GetWorkingPeriodsAsync(doctor.Id, Arg.Any<CancellationToken>());
        await _reports.Received(1).GetTimeOffAsync(start, end, doctor.Id, Arg.Any<CancellationToken>());
        await _reports.Received(1).GetUnresolvedAsync(start, end, doctor.Id, 50, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_RejectsAPeriodThatIncludesTheClinicsToday()
    {
        GivenDoctor();
        GivenClinicNow(Sunday.ToDateTime(new TimeOnly(23, 59)));

        var act = () => Report();

        (await act.Should().ThrowAsync<ValidationException>()).Which.Errors.Should().ContainSingle();
    }

    private Task<AppointmentReportModel> Report(Guid? doctorId = null) =>
        _sut.Handle(new GetAppointmentReportQuery(Monday, Sunday, doctorId), CancellationToken.None);

    private void GivenClinicNow(DateTime now) => _clock.GetLocalNowAsync(Arg.Any<CancellationToken>()).Returns(now);

    private ReportDoctor GivenDoctor(string name = "Ana") => GivenDoctor(name, LongAgo);

    private ReportDoctor GivenDoctor(string name, bool active) => GivenDoctor(name, LongAgo, active);

    private ReportDoctor GivenDoctor(DateTime? first) => GivenDoctor("Ana", first);

    private ReportDoctor GivenDoctor(string name, DateTime? first, bool active = true)
    {
        var doctor = new ReportDoctor(Guid.NewGuid(), name, active, first);
        _doctors.Add(doctor);
        return doctor;
    }

    private void Add(ReportDoctor doctor, AppointmentStatus status, int count = 1)
    {
        for (var i = 0; i < count; i++)
        {
            var slot = _appointments.Count(a => a.DoctorId == doctor.Id);
            _appointments.Add(new ReportAppointment(
                doctor.Id, At(Monday.AddDays(slot / 20), 8).AddMinutes(slot % 20 * 30), 30, status));
        }
    }

    private static DateTime At(DateOnly date, int hour) => date.ToDateTime(new TimeOnly(hour, 0));
}
