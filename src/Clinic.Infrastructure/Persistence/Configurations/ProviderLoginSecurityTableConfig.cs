using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class ProviderLoginSecurityTableConfig : IEntityTypeConfiguration<ProviderLoginSecurity>
{
  public void Configure(EntityTypeBuilder<ProviderLoginSecurity> builder)
  {
    builder.ToTable("provider_login_security");

    // ----------------------
    // Unique identifier
    // ----------------------
    builder.Property(e => e.Id)
      .ValueGeneratedNever()
      .HasColumnName("id");

    // ----------------------
    // Business columns
    // ----------------------
    builder.Property(e => e.CustomerId)
        .HasDefaultValue("")
        .HasColumnName("customer_id");
    builder.Property(e => e.ProviderId)
      .HasColumnName("provider_id");

    builder.Property(e => e.FailedAttempts)
      .HasColumnName("failed_attempts");

    builder.Property(e => e.LastFailedAtUtc)
      .HasColumnName("last_failed_at_utc");
    builder.Property(e => e.LockoutUntilUtc)
      .HasColumnName("lockout_until_utc");

    // ----------------------
    // Query indexes
    // ----------------------
    builder.HasIndex(e => new { e.CustomerId, e.ProviderId }, "IX_provider_login_security_customer_id_provider_id")
      .IsUnique();
    builder.HasIndex(e => e.ProviderId, "IX_provider_login_security_provider_id")
      .IsUnique();

    // ----------------------
    // Relationships
    // ----------------------
    builder.HasOne(d => d.Provider)
      .WithOne(p => p.ProviderLoginSecurity)
      .HasForeignKey<ProviderLoginSecurity>(d => d.ProviderId);
  }
}