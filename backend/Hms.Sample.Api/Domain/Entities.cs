namespace Hms.Sample.Domain;

public enum AppointmentStatus { Confirmed, Cancelled }

/// <summary>An outpatient clinic (specialty department) inside the facility.</summary>
public sealed class Clinic
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int SortOrder { get; set; }
    public string Name { get; set; } = "";
    /// <summary>UI hint only: which icon and accent colour the screen shows for this clinic.</summary>
    public string Icon { get; set; } = "";
    public string Color { get; set; } = "";
    public List<Doctor> Doctors { get; set; } = new();
}

public sealed class Doctor
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClinicId { get; set; }
    public Clinic? Clinic { get; set; }
    public string Name { get; set; } = "";
    public string Title { get; set; } = "";
    public string Specialty { get; set; } = "";
    public decimal Fee { get; set; }
    /// <summary>Length of one appointment for this doctor.</summary>
    public int SlotMinutes { get; set; }
    public List<WorkingPeriod> Periods { get; set; } = new();
}

/// <summary>A weekly working period, e.g. Sunday 17:00–21:00 (Riyadh wall-clock time).</summary>
public sealed class WorkingPeriod
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DoctorId { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
}

public sealed class Appointment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public long Sequence { get; set; }
    public string Number { get; set; } = "";
    public Guid DoctorId { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string PatientName { get; set; } = "";
    /// <summary>Normalized 05xxxxxxxx.</summary>
    public string Mobile { get; set; } = "";
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Confirmed;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
