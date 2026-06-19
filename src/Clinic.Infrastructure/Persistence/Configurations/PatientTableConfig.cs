using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;
using Clinic.Infrastructure.Persistence.Extensions;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class PatientTableConfig : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("patients");

        builder.MapAuditableEntity();

        // ----------------------
        // Business columns
        // ----------------------
        builder.Property(e => e.PersonId)
            .HasColumnName("person_id");
        builder.Property(e => e.ProviderId)
            .HasColumnName("provider_id");
        builder.Property(e => e.CurrencyId)
            .HasColumnName("currency_id");

        builder.Property(e => e.IsVip)
            .HasColumnName("is_vip");
        builder.Property(e => e.VipStatusDate)
            .HasColumnName("vip_status_date");

        // ----------------------
        // Query indexes
        // ----------------------
        builder.HasIndex(e => e.CurrencyId, "IX_patients_currency_id");
        builder.HasIndex(e => e.CustomerId, "IX_patients_customer_id");
        builder.HasIndex(e => e.PersonId, "IX_patients_person_id")
            .IsUnique();
        builder.HasIndex(e => e.ProviderId, "IX_patients_provider_id");

        builder.HasIndex(e => new { e.CustomerId, e.PersonId }, "IX_patients_customer_id_person_id");
        builder.HasIndex(e => new { e.CustomerId, e.ProviderId }, "IX_patients_customer_id_provider_id");

        // ----------------------
        // Relationships
        // ----------------------
        builder.HasOne(d => d.Currency)
            .WithMany(p => p.Patients)
            .HasForeignKey(d => d.CurrencyId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(d => d.Person)
            .WithOne(p => p.Patient)
            .HasForeignKey<Patient>(d => d.PersonId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(d => d.Provider)
            .WithMany(p => p.Patients)
            .HasForeignKey(d => d.ProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull);
    }
}