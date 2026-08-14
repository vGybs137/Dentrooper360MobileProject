using System;
using System.Collections.Generic;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class Provider
{
    public string Id { get; set; } = null!;

    public string? CoreId { get; set; }

    public Guid CustomerId { get; set; }

    public Guid PersonId { get; set; }

    public string Username { get; set; } = null!;

    public string Password { get; set; } = null!;

    public int? Color { get; set; }

    public TimeOnly WorkingHoursStart { get; set; }

    public TimeOnly WorkingHoursEnd { get; set; }

    public DateTimeOffset? LastSuccessfulLogin { get; set; }

    public int LoginAttempts { get; set; }

    public bool IsLocked { get; set; }

    public DateTimeOffset? LockedUntil { get; set; }

    public virtual ICollection<Appointment> AppointmentCreatedByProviders { get; set; } = [];

    public virtual ICollection<Appointment> AppointmentDeletedByProviders { get; set; } = [];

    public virtual ICollection<Appointment> AppointmentProviders { get; set; } = [];

    public virtual ICollection<Appointment> AppointmentUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Patient> PatientCreatedByProviders { get; set; } = [];

    public virtual ICollection<Patient> PatientDeletedByProviders { get; set; } = [];

    public virtual ICollection<Patient> PatientUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Payment> PaymentCreatedByProviders { get; set; } = [];

    public virtual ICollection<Payment> PaymentDeletedByProviders { get; set; } = [];

    public virtual ICollection<Payment> PaymentProviders { get; set; } = [];

    public virtual ICollection<Payment> PaymentUpdatedByProviders { get; set; } = [];

    public virtual Person Person { get; set; } = null!;

    public virtual ICollection<Person> PersonCreatedByProviders { get; set; } = [];

    public virtual ICollection<Person> PersonDeletedByProviders { get; set; } = [];

    public virtual ICollection<Person> PersonUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Recall> RecallCreatedByProviders { get; set; } = [];

    public virtual ICollection<Recall> RecallDeletedByProviders { get; set; } = [];

    public virtual ICollection<Recall> RecallProviders { get; set; } = [];

    public virtual ICollection<Recall> RecallUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Service> ServiceCreatedByProviders { get; set; } = [];

    public virtual ICollection<Service> ServiceDeletedByProviders { get; set; } = [];

    public virtual ICollection<Service> ServiceProviders { get; set; } = [];

    public virtual ICollection<Service> ServiceUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Title> TitleCreatedByProviders { get; set; } = [];

    public virtual ICollection<Title> TitleUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Title> TitleDeletedByProviders { get; set; } = [];
}
