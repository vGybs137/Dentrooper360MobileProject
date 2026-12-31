using System.Globalization;
using Clinic.Infrastructure.Persistence.Configurations;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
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
        modelBuilder.ApplyConfiguration(new DevicePairingTableConfiguration());
        modelBuilder.ApplyConfiguration(new OperatorSessionTableConfiguration());
        modelBuilder.ApplyConfiguration(new RegistrationRecoveryCredentialTableConfiguration());
        modelBuilder.ApplyConfiguration(new SessionRefreshTokenTableConfiguration());
        modelBuilder.ApplyConfiguration(new AuthAuditLogTableConfiguration());
        modelBuilder.ApplyConfiguration(new RecallTableConfiguration());
        modelBuilder.ApplyConfiguration(new ServiceStatusTableConfiguration());
        modelBuilder.ApplyConfiguration(new ServiceTableConfiguration());
        modelBuilder.ApplyConfiguration(new TitleTableConfiguration());
        modelBuilder.ApplyConfiguration(new MobileSyncOutboxTableConfiguration());

        ConfigurePairingPrincipalCustomerCheck(modelBuilder);
        ConfigureOutboxAttributionCheck(modelBuilder);

        if (string.Equals(Database.ProviderName, "Microsoft.EntityFrameworkCore.Sqlite", StringComparison.Ordinal))
        {
            ConfigureSqliteDateTimeOffsets(modelBuilder);
        }

        OnModelCreatingPartial(modelBuilder);
    }

    public override int SaveChanges()
    {
        SynchronizePairingPrincipalCustomerIds();
        return base.SaveChanges();
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        SynchronizePairingPrincipalCustomerIds();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SynchronizePairingPrincipalCustomerIds();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        SynchronizePairingPrincipalCustomerIds();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ConfigurePairingPrincipalCustomerCheck(ModelBuilder modelBuilder)
    {
        bool sqlite = string.Equals(
            Database.ProviderName,
            "Microsoft.EntityFrameworkCore.Sqlite",
            StringComparison.Ordinal);
        modelBuilder.Entity<DevicePairing>().ToTable(
            "device_pairings",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_device_pairings_principal_customer_id",
                    sqlite
                        ? "principal_customer_id = IFNULL(customer_id, '00000000-0000-0000-0000-000000000000')"
                        : "[principal_customer_id] = ISNULL([customer_id], '00000000-0000-0000-0000-000000000000')");
            });
    }

    private void ConfigureOutboxAttributionCheck(ModelBuilder modelBuilder)
    {
        bool sqlite = string.Equals(
            Database.ProviderName,
            "Microsoft.EntityFrameworkCore.Sqlite",
            StringComparison.Ordinal);
        modelBuilder.Entity<MobileSyncOutbox>().ToTable(
            "mobile_sync_outbox",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_mobile_sync_outbox_operator_attribution",
                    sqlite
                        ? "(operator_id IS NULL AND operator_core_id IS NULL AND operator_session_id IS NULL) OR (operator_id IS NOT NULL AND operator_core_id IS NOT NULL AND operator_core_id <> '' AND operator_session_id IS NOT NULL)"
                        : "([operator_id] IS NULL AND [operator_core_id] IS NULL AND [operator_session_id] IS NULL) OR ([operator_id] IS NOT NULL AND [operator_core_id] IS NOT NULL AND [operator_core_id] <> N'' AND [operator_session_id] IS NOT NULL)");
            });
    }

    private void SynchronizePairingPrincipalCustomerIds()
    {
        foreach (EntityEntry<DevicePairing> entry in ChangeTracker.Entries<DevicePairing>())
        {
            // Added rows can set the alternate-key principal. Existing unpaired rows
            // claim a customer through a combined UPDATE because EF cannot modify keys.
            if (entry.State != EntityState.Added)
                continue;

            entry.Property<Guid>("PrincipalCustomerId").CurrentValue =
                entry.Entity.CustomerId ?? Guid.Empty;
        }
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
