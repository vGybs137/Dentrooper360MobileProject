using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Models;

namespace Clinic.Infrastructure.Persistence.Configurations;

public class ProviderTableConfiguration : IEntityTypeConfiguration<Provider>
{
    public void Configure(EntityTypeBuilder<Provider> builder)
    {
        // ============================================================
        // Primary Key
        // ============================================================

        builder.HasKey(x => x.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id");

        // ============================================================
        // Tenant Keys
        // ============================================================

        builder.Property(e => e.CoreId)
            .HasMaxLength(150)
            .HasColumnName("core_id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        // ============================================================
        // Foreign Keys
        // ============================================================

        builder.Property(e => e.PersonId).HasColumnName("person_id");

        // ============================================================
        // Business Fields
        // ============================================================

        builder.ToTable("providers");


        builder.Property(e => e.Color).HasColumnName("color");

        builder.Property(e => e.IsLocked).HasColumnName("is_locked");

        builder.Property(e => e.LastSuccessfulLogin).HasColumnName("last_successful_login");

        builder.Property(e => e.LockedUntil).HasColumnName("locked_until");

        builder.Property(e => e.LoginAttempts).HasColumnName("login_attempts");

        builder.Property(e => e.Password)
            .IsUnicode(false)
            .HasColumnName("password");

        builder.Property(e => e.Username)
            .HasMaxLength(15)
            .IsUnicode(false)
            .HasColumnName("username");

        builder.Property(e => e.WorkingHoursEnd).HasColumnName("working_hours_end");

        builder.Property(e => e.WorkingHoursStart).HasColumnName("working_hours_start");

        // ============================================================
        // Indexes
        // ============================================================

        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_providers_customer_id_core_id")
            .IsUnique()
            .HasFilter("([core_id] IS NOT NULL)");

        // ============================================================
        // Relationships
        // ============================================================

        builder.HasOne(d => d.Person).WithMany(p => p.Providers)
            .HasForeignKey(d => d.PersonId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_providers_person");
    }
}
