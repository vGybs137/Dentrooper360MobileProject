using System.Globalization;
using Clinic.Infrastructure.Persistence.Configurations;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Clinic.Infrastructure.Persistence;

public partial class ClinicDbContext(DbContextOptions<ClinicDbContext> options) : DbContext(options)
{
    public virtual DbSet<Appointment> Appointments => Set<Appointment>();

    public virtual DbSet<AppointmentType> AppointmentTypes => Set<AppointmentType>();

    public virtual DbSet<BloodType> BloodTypes => Set<BloodType>();

    public virtual DbSet<Currency> Currencies => Set<Currency>();

    public virtual DbSet<CustomerDefaultCurrency> CustomerDefaultCurrencies => Set<CustomerDefaultCurrency>();

    public virtual DbSet<Gender> Genders => Set<Gender>();

    public virtual DbSet<Location> Locations => Set<Location>();

    public virtual DbSet<Patient> Patients => Set<Patient>();

    public virtual DbSet<Payment> Payments => Set<Payment>();

    public virtual DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();

    public virtual DbSet<PaymentType> PaymentTypes => Set<PaymentType>();

    public virtual DbSet<Person> Persons => Set<Person>();

    public virtual DbSet<Provider> Providers => Set<Provider>();

    public virtual DbSet<LegacyRole> LegacyRoles => Set<LegacyRole>();

    public virtual DbSet<Role> Roles => Set<Role>();

    public virtual DbSet<Operator> Operators => Set<Operator>();

    public virtual DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public virtual DbSet<ProviderClinicMembership> ProviderClinicMemberships => Set<ProviderClinicMembership>();

    public virtual DbSet<ProviderWorkingHours> ProviderWorkingHours => Set<ProviderWorkingHours>();

    public virtual DbSet<CoreSession> CoreSessions => Set<CoreSession>();

    public virtual DbSet<DeviceSession> DeviceSessions => Set<DeviceSession>();

    public virtual DbSet<OperatorSession> OperatorSessions => Set<OperatorSession>();

    public virtual DbSet<RegistrationRecoveryCredential> RegistrationRecoveryCredentials => Set<RegistrationRecoveryCredential>();

    public virtual DbSet<SessionRefreshToken> SessionRefreshTokens => Set<SessionRefreshToken>();

    public virtual DbSet<DevicePairing> DevicePairings => Set<DevicePairing>();

    public virtual DbSet<AuthAuditLog> AuthAuditLogs => Set<AuthAuditLog>();

    public virtual DbSet<Recall> Recalls => Set<Recall>();

    public virtual DbSet<Service> Services => Set<Service>();

    public virtual DbSet<ServiceStatus> ServiceStatuses => Set<ServiceStatus>();

    public virtual DbSet<Title> Titles => Set<Title>();

    public virtual DbSet<MobileSyncOutbox> MobileSyncOutbox => Set<MobileSyncOutbox>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new AppointmentTableConfiguration());
        modelBuilder.ApplyConfiguration(new AppointmentTypeTableConfiguration());
        modelBuilder.ApplyConfiguration(new BloodTypeTableConfiguration());
        modelBuilder.ApplyConfiguration(new CurrencyTableConfiguration());
        modelBuilder.ApplyConfiguration(new CustomerDefaultCurrencyTableConfiguration());
        modelBuilder.ApplyConfiguration(new GenderTableConfiguration());
        modelBuilder.ApplyConfiguration(new LocationTableConfiguration());
        modelBuilder.ApplyConfiguration(new PatientTableConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentMethodTableConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentTypeTableConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentTableConfiguration());
        modelBuilder.ApplyConfiguration(new PersonTableConfiguration());
        modelBuilder.ApplyConfiguration(new LegacyRoleTableConfiguration());
        modelBuilder.ApplyConfiguration(new ProviderTableConfiguration());
        modelBuilder.ApplyConfiguration(new RoleTableConfiguration());
        modelBuilder.ApplyConfiguration(new OperatorTableConfiguration());
        modelBuilder.ApplyConfiguration(new RolePermissionTableConfiguration());
        modelBuilder.ApplyConfiguration(new ProviderClinicMembershipTableConfiguration());
        modelBuilder.ApplyConfiguration(new ProviderWorkingHoursTableConfiguration());
        modelBuilder.ApplyConfiguration(new CoreSessionTableConfiguration());
        modelBuilder.ApplyConfiguration(new DeviceSessionTableConfiguration());
        modelBuilder.ApplyConfiguration(new OperatorSessionTableConfiguration());
        modelBuilder.ApplyConfiguration(new RegistrationRecoveryCredentialTableConfiguration());
        modelBuilder.ApplyConfiguration(new SessionRefreshTokenTableConfiguration());
        modelBuilder.ApplyConfiguration(new DevicePairingTableConfiguration());
        modelBuilder.ApplyConfiguration(new AuthAuditLogTableConfiguration());
        modelBuilder.ApplyConfiguration(new RecallTableConfiguration());
        modelBuilder.ApplyConfiguration(new ServiceStatusTableConfiguration());
        modelBuilder.ApplyConfiguration(new ServiceTableConfiguration());
        modelBuilder.ApplyConfiguration(new TitleTableConfiguration());
        modelBuilder.ApplyConfiguration(new MobileSyncOutboxTableConfiguration());

        if (string.Equals(Database.ProviderName, "Microsoft.EntityFrameworkCore.Sqlite", StringComparison.Ordinal))
        {
            ConfigureSqliteDateTimeOffsets(modelBuilder);
        }

        OnModelCreatingPartial(modelBuilder);
    }

    private static void ConfigureSqliteDateTimeOffsets(ModelBuilder modelBuilder)
    {
        ValueConverter<DateTimeOffset, string> converter = new(
            value => value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
            raw => DateTimeOffset.Parse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));

        ValueConverter<DateTimeOffset?, string?> nullableConverter = new(
            value => value.HasValue
                ? value.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)
                : null,
            raw => raw == null
                ? null
                : DateTimeOffset.Parse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));

        foreach (IMutableEntityType entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (IMutableProperty property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTimeOffset))
                    property.SetValueConverter(converter);
                else if (property.ClrType == typeof(DateTimeOffset?))
                    property.SetValueConverter(nullableConverter);
            }
        }
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
