using Clinic.Infrastructure.Persistence.Configurations;
using Clinic.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Persistence;

public partial class ClinicDbContext(DbContextOptions<ClinicDbContext> options) : DbContext(options)
{
  public virtual DbSet<Appointment> Appointments => Set<Appointment>();

  public virtual DbSet<AppointmentType> AppointmentTypes => Set<AppointmentType>();

  public virtual DbSet<BloodType> BloodTypes => Set<BloodType>();

  public virtual DbSet<Currency> Currencies => Set<Currency>();

  public virtual DbSet<DevicePairing> DevicePairings => Set<DevicePairing>();

  public virtual DbSet<Gender> Genders => Set<Gender>();

  public virtual DbSet<Location> Locations => Set<Location>();

  public virtual DbSet<MobileSyncOutbox> MobileSyncOutboxes => Set<MobileSyncOutbox>();

  public virtual DbSet<Patient> Patients => Set<Patient>();

  public virtual DbSet<Payment> Payments => Set<Payment>();

  public virtual DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();

  public virtual DbSet<PaymentType> PaymentTypes => Set<PaymentType>();

  public virtual DbSet<Person> Persons => Set<Person>();

  public virtual DbSet<Provider> Providers => Set<Provider>();

  public virtual DbSet<ProviderLocation> ProviderLocations => Set<ProviderLocation>();

  public virtual DbSet<ProviderLoginSecurity> ProviderLoginSecurities => Set<ProviderLoginSecurity>();

  public virtual DbSet<Recall> Recalls => Set<Recall>();

  public virtual DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

  public virtual DbSet<Role> Roles => Set<Role>();

  public virtual DbSet<Service> Services => Set<Service>();

  public virtual DbSet<ServiceStatus> ServiceStatuses => Set<ServiceStatus>();

  public virtual DbSet<SyncAuditLog> SyncAuditLogs => Set<SyncAuditLog>();

  public virtual DbSet<Title> Titles => Set<Title>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    modelBuilder.ApplyConfiguration(new AppointmentTableConfig());
    modelBuilder.ApplyConfiguration(new AppointmentTypeTableConfig());
    modelBuilder.ApplyConfiguration(new BloodTypeTableConfig());
    modelBuilder.ApplyConfiguration(new CurrencyTableConfig());
    modelBuilder.ApplyConfiguration(new DevicePairingTableConfig());
    modelBuilder.ApplyConfiguration(new GenderTableConfig());
    modelBuilder.ApplyConfiguration(new LocationTableConfig());
    modelBuilder.ApplyConfiguration(new MobileSyncOutboxTableConfig());
    modelBuilder.ApplyConfiguration(new PatientTableConfig());
    modelBuilder.ApplyConfiguration(new PaymentMethodTableConfig());
    modelBuilder.ApplyConfiguration(new PaymentTableConfig());
    modelBuilder.ApplyConfiguration(new PaymentTypeTableConfig());
    modelBuilder.ApplyConfiguration(new PersonTableConfig());
    modelBuilder.ApplyConfiguration(new ProviderLocationTableConfig());
    modelBuilder.ApplyConfiguration(new ProviderLoginSecurityTableConfig());
    modelBuilder.ApplyConfiguration(new ProviderTableConfig());
    modelBuilder.ApplyConfiguration(new RecallTableConfig());
    modelBuilder.ApplyConfiguration(new RefreshTokenTableConfig());
    modelBuilder.ApplyConfiguration(new RoleTableConfig());
    modelBuilder.ApplyConfiguration(new ServiceStatusTableConfig());
    modelBuilder.ApplyConfiguration(new ServiceTableConfig());
    modelBuilder.ApplyConfiguration(new SyncAuditLogTableConfig());
    modelBuilder.ApplyConfiguration(new TitleTableConfig());

    OnModelCreatingPartial(modelBuilder);
  }

  partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
