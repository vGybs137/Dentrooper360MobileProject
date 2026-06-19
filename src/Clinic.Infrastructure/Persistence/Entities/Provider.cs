using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class Provider : AuditEntity
{
    public Guid PersonId { get; set; }
    public Guid RoleId { get; set; }

    public string Password { get; set; } = null!;
    public string Username { get; set; } = null!;

    public int? Color { get; set; }

    public TimeOnly CalendarStartTime { get; set; }
    public TimeOnly CalendarEndTime { get; set; }


    public virtual ICollection<Appointment> AppointmentCreatedByProviders { get; set; } = [];
    public virtual ICollection<Appointment> AppointmentModifiedByProviders { get; set; } = [];
    public virtual ICollection<Appointment> AppointmentProviders { get; set; } = [];
    public virtual ICollection<MobileSyncOutbox> MobileSyncOutboxes { get; set; } = [];
    public virtual ICollection<Patient> Patients { get; set; } = [];
    public virtual ICollection<Payment> PaymentCreatedByProviders { get; set; } = [];
    public virtual ICollection<Payment> PaymentModifiedByProviders { get; set; } = [];
    public virtual ICollection<Payment> PaymentProviders { get; set; } = [];
    public virtual ICollection<Person> PersonCreatedByProviders { get; set; } = [];
    public virtual ICollection<Person> PersonModifiedByProviders { get; set; } = [];
    public virtual ICollection<ProviderLocation> ProviderLocations { get; set; } = [];
    public virtual ICollection<Recall> RecallCreatedByProviders { get; set; } = [];
    public virtual ICollection<Recall> RecallModifiedByProviders { get; set; } = [];
    public virtual ICollection<Recall> RecallProviders { get; set; } = [];
    public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = [];
    public virtual ICollection<Service> ServiceCreatedByProviders { get; set; } = [];
    public virtual ICollection<Service> ServiceModifiedByProviders { get; set; } = [];
    public virtual ICollection<Service> ServiceProviders { get; set; } = [];

    public virtual Person Person { get; set; } = null!;
    public virtual ProviderLoginSecurity? ProviderLoginSecurity { get; set; }
    public virtual Role Role { get; set; } = null!;
}
