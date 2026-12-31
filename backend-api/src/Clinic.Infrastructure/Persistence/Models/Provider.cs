using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class Provider : IAuditableEntity, IStringKeyedEntity
{
    public string Id { get; set; } = null!;

    public string? CoreId { get; set; }

    public Guid CustomerId { get; set; }

    public Guid PersonId { get; set; }

    public string Username { get; set; } = null!;

    public string Password { get; set; } = null!;

    public int? Color { get; set; }

    public string RoleId { get; set; } = null!;

    public DateTimeOffset? LastSuccessfulLogin { get; set; }

    public int LoginAttempts { get; set; }

    public bool IsLocked { get; set; }

    public DateTimeOffset? LockedUntil { get; set; }

    public string? CreatedByProviderId { get; set; }

    public string? UpdatedByProviderId { get; set; }

    public string? DeletedByProviderId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public DateTimeOffset LastSyncedAt { get; set; }

    public DateTimeOffset LastModifiedAt { get; set; }

    public virtual Person Person { get; set; } = null!;

    public virtual LegacyRole Role { get; set; } = null!;

    public virtual ICollection<OperatorSession> OperatorSessions { get; set; } = [];

    public virtual ICollection<Operator> Operators { get; set; } = [];

    public virtual Provider? CreatedByProvider { get; set; }

    public virtual Provider? UpdatedByProvider { get; set; }

    public virtual Provider? DeletedByProvider { get; set; }

    public virtual ICollection<Appointment> AppointmentCreatedByProviders { get; set; } = [];

    public virtual ICollection<Appointment> AppointmentDeletedByProviders { get; set; } = [];

    public virtual ICollection<Appointment> AppointmentProviders { get; set; } = [];

    public virtual ICollection<Appointment> AppointmentUpdatedByProviders { get; set; } = [];

    public virtual ICollection<AppointmentType> AppointmentTypeCreatedByProviders { get; set; } = [];

    public virtual ICollection<AppointmentType> AppointmentTypeDeletedByProviders { get; set; } = [];

    public virtual ICollection<AppointmentType> AppointmentTypeUpdatedByProviders { get; set; } = [];

    public virtual ICollection<BloodType> BloodTypeCreatedByProviders { get; set; } = [];

    public virtual ICollection<BloodType> BloodTypeDeletedByProviders { get; set; } = [];

    public virtual ICollection<BloodType> BloodTypeUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Currency> CurrencyCreatedByProviders { get; set; } = [];

    public virtual ICollection<Currency> CurrencyDeletedByProviders { get; set; } = [];

    public virtual ICollection<Currency> CurrencyUpdatedByProviders { get; set; } = [];

    public virtual ICollection<CustomerDefaultCurrency> CustomerDefaultCurrencyCreatedByProviders { get; set; } = [];

    public virtual ICollection<CustomerDefaultCurrency> CustomerDefaultCurrencyDeletedByProviders { get; set; } = [];

    public virtual ICollection<CustomerDefaultCurrency> CustomerDefaultCurrencyUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Gender> GenderCreatedByProviders { get; set; } = [];

    public virtual ICollection<Gender> GenderDeletedByProviders { get; set; } = [];

    public virtual ICollection<Gender> GenderUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Location> LocationCreatedByProviders { get; set; } = [];

    public virtual ICollection<Location> LocationDeletedByProviders { get; set; } = [];

    public virtual ICollection<Location> LocationUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Patient> PatientCreatedByProviders { get; set; } = [];

    public virtual ICollection<Patient> PatientDeletedByProviders { get; set; } = [];

    public virtual ICollection<Patient> PatientUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Payment> PaymentCreatedByProviders { get; set; } = [];

    public virtual ICollection<Payment> PaymentDeletedByProviders { get; set; } = [];

    public virtual ICollection<Payment> PaymentProviders { get; set; } = [];

    public virtual ICollection<Payment> PaymentUpdatedByProviders { get; set; } = [];

    public virtual ICollection<PaymentMethod> PaymentMethodCreatedByProviders { get; set; } = [];

    public virtual ICollection<PaymentMethod> PaymentMethodDeletedByProviders { get; set; } = [];

    public virtual ICollection<PaymentMethod> PaymentMethodUpdatedByProviders { get; set; } = [];

    public virtual ICollection<PaymentType> PaymentTypeCreatedByProviders { get; set; } = [];

    public virtual ICollection<PaymentType> PaymentTypeDeletedByProviders { get; set; } = [];

    public virtual ICollection<PaymentType> PaymentTypeUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Person> PersonCreatedByProviders { get; set; } = [];

    public virtual ICollection<Person> PersonDeletedByProviders { get; set; } = [];

    public virtual ICollection<Person> PersonUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Provider> ProviderCreatedByProviders { get; set; } = [];

    public virtual ICollection<Provider> ProviderDeletedByProviders { get; set; } = [];

    public virtual ICollection<Provider> ProviderUpdatedByProviders { get; set; } = [];

    public virtual ICollection<ProviderWorkingHours> ProviderWorkingHours { get; set; } = [];

    public virtual ICollection<ProviderWorkingHours> ProviderWorkingHoursCreatedByProviders { get; set; } = [];

    public virtual ICollection<ProviderWorkingHours> ProviderWorkingHoursDeletedByProviders { get; set; } = [];

    public virtual ICollection<ProviderWorkingHours> ProviderWorkingHoursUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Recall> RecallCreatedByProviders { get; set; } = [];

    public virtual ICollection<Recall> RecallDeletedByProviders { get; set; } = [];

    public virtual ICollection<Recall> RecallProviders { get; set; } = [];

    public virtual ICollection<Recall> RecallUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Service> ServiceCreatedByProviders { get; set; } = [];

    public virtual ICollection<Service> ServiceDeletedByProviders { get; set; } = [];

    public virtual ICollection<Service> ServiceProviders { get; set; } = [];

    public virtual ICollection<Service> ServiceUpdatedByProviders { get; set; } = [];

    public virtual ICollection<ServiceStatus> ServiceStatusCreatedByProviders { get; set; } = [];

    public virtual ICollection<ServiceStatus> ServiceStatusDeletedByProviders { get; set; } = [];

    public virtual ICollection<ServiceStatus> ServiceStatusUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Title> TitleCreatedByProviders { get; set; } = [];

    public virtual ICollection<Title> TitleUpdatedByProviders { get; set; } = [];

    public virtual ICollection<Title> TitleDeletedByProviders { get; set; } = [];
}
