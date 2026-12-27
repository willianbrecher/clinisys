using CliniSys.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CliniSys.Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ClinicSettings> ClinicSettings => Set<ClinicSettings>();
    public DbSet<HealthPlan> HealthPlans => Set<HealthPlan>();
    public DbSet<AppointmentType> AppointmentTypes => Set<AppointmentType>();
    public DbSet<DoctorWorkingPeriod> DoctorWorkingPeriods => Set<DoctorWorkingPeriod>();
    public DbSet<AppointmentReminder> AppointmentReminders => Set<AppointmentReminder>();
    public DbSet<DoctorTimeOff> DoctorTimeOff => Set<DoctorTimeOff>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.UseOpenIddict();

        builder.Entity<Doctor>(e =>
        {
            e.HasKey(d => d.Id);
            e.HasOne(d => d.User).WithOne()
             .HasForeignKey<Doctor>(d => d.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<HealthPlan>(e => e.HasKey(hp => hp.Id));

        builder.Entity<Patient>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasOne(p => p.HealthPlan).WithMany()
             .HasForeignKey(p => p.HealthPlanId).OnDelete(DeleteBehavior.Restrict);
            // Without the sentinel, EF Core takes false as "not set" and the database stores true.
            e.Property(p => p.ReceivesReminders).HasDefaultValue(true).HasSentinel(true);
        });

        // Npgsql rejects DateTime.Kind != Utc for "timestamp with time zone" columns; incoming
        // wall-clock values arrive with Kind=Unspecified (no offset in the request JSON), so stamp
        // Kind=Utc without shifting the value before it reaches SaveChangesAsync.
        var utcKind = new ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

        builder.Entity<Appointment>(e =>
        {
            e.HasKey(a => a.Id);
            e.HasOne(a => a.Patient).WithMany()
             .HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Doctor).WithMany()
             .HasForeignKey(a => a.DoctorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.AppointmentType).WithMany()
             .HasForeignKey(a => a.AppointmentTypeId).OnDelete(DeleteBehavior.Restrict);

            e.Property(a => a.StartsAt).HasConversion(utcKind);
            e.Property(a => a.CreatedAt).HasConversion(utcKind);
            e.Property(a => a.ScheduledAt).HasConversion(utcKind);
            e.Property(a => a.ArrivedAt).HasConversion(utcKind);
            e.Property(a => a.VisitStartedAt).HasConversion(utcKind);
            e.Property(a => a.VisitEndedAt).HasConversion(utcKind);
            // Mapped by Npgsql to the system column xmin, so it needs no column of its own.
            e.Property<uint>("Version").IsRowVersion();
        });

        builder.Entity<AppointmentReminder>(e =>
        {
            e.HasKey(r => r.Id);
            e.HasIndex(r => new { r.AppointmentId, r.ScheduledAt }).IsUnique();
            e.HasOne<Appointment>().WithMany()
             .HasForeignKey(r => r.AppointmentId).OnDelete(DeleteBehavior.Cascade);
            e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.Reason).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.ScheduledAt).HasConversion(utcKind);
            e.Property(r => r.UpdatedAt).HasConversion(utcKind);
        });

        builder.Entity<AppointmentType>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Name).HasMaxLength(100);
            e.Property(t => t.Color).HasMaxLength(7);
        });

        builder.Entity<DoctorWorkingPeriod>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.DoctorId);
            e.HasOne<Doctor>().WithMany()
             .HasForeignKey(p => p.DoctorId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<DoctorTimeOff>(e =>
        {
            e.HasKey(t => t.Id);
            e.HasIndex(t => new { t.DoctorId, t.StartsAt });
            e.HasOne<Doctor>().WithMany()
             .HasForeignKey(t => t.DoctorId).OnDelete(DeleteBehavior.Cascade);
            e.Property(t => t.StartsAt).HasConversion(utcKind);
            e.Property(t => t.EndsAt).HasConversion(utcKind);
            e.Property(t => t.Reason).HasMaxLength(200);
        });

        builder.Entity<ClinicSettings>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.TimeZoneId).HasMaxLength(100).HasDefaultValue("America/Sao_Paulo");
            e.Property(s => s.Name).HasMaxLength(200);
            e.Property(s => s.Address).HasMaxLength(300);
            e.Property(s => s.Phone).HasMaxLength(30);
            e.Property(s => s.ReminderHoursBefore).HasDefaultValue(24);
            e.Property(s => s.ReminderLanguage).HasMaxLength(10).HasDefaultValue("pt-BR");
        });
    }
}
