using Microsoft.EntityFrameworkCore;
using Hms.Sample.Domain;

namespace Hms.Sample.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<WorkingPeriod> WorkingPeriods => Set<WorkingPeriod>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Clinic>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Icon).HasMaxLength(30);
            e.Property(x => x.Color).HasMaxLength(20);
            e.HasMany(x => x.Doctors).WithOne(d => d.Clinic).HasForeignKey(d => d.ClinicId);
        });
        b.Entity<Doctor>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Title).HasMaxLength(60);
            e.Property(x => x.Specialty).HasMaxLength(100);
            e.Property(x => x.Fee).HasPrecision(18, 2);
            e.HasMany(x => x.Periods).WithOne().HasForeignKey(p => p.DoctorId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Appointment>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20);
            e.Property(x => x.PatientName).HasMaxLength(80);
            e.Property(x => x.Mobile).HasMaxLength(10);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => new { x.DoctorId, x.Mobile, x.Date });
            // Last line of defence against two people taking the same slot at the same moment (SQL Server).
            e.HasIndex(x => new { x.DoctorId, x.Date, x.StartTime }).IsUnique().HasFilter("[Status] = 'Confirmed'");
        });
    }
}
