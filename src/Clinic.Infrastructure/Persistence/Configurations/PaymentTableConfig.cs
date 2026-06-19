using Clinic.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Extensions;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class PaymentTableConfig : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");

        builder.MapAuditableEntity();

        // ----------------------
        // Business columns
        // ----------------------
        builder.Property(e => e.ProviderId)
            .HasColumnName("provider_id");
        builder.Property(e => e.PatientId)
            .HasColumnName("patient_id");
        builder.Property(e => e.CurrencyId)
            .HasColumnName("currency_id");
        builder.Property(e => e.MethodId)
        .HasColumnName("method_id");
        builder.Property(e => e.TypeId)
            .HasColumnName("type_id");

        builder.Property(e => e.AmountMinor)
            .HasColumnName("amount_minor");

        builder.Property(e => e.Date)
            .HasColumnName("date");

        builder.Property(e => e.Note)
            .HasColumnName("note");

        // ----------------------
        // Query indexes
        // ----------------------
        builder.HasIndex(e => e.CreatedByProviderId, "IX_payments_created_by_provider_id");
        builder.HasIndex(e => e.CurrencyId, "IX_payments_currency_id");
        builder.HasIndex(e => e.CustomerId, "IX_payments_customer_id");
        builder.HasIndex(e => e.MethodId, "IX_payments_method_id");
        builder.HasIndex(e => e.ModifiedByProviderId, "IX_payments_modified_by_provider_id");
        builder.HasIndex(e => e.PatientId, "IX_payments_patient_id");
        builder.HasIndex(e => e.ProviderId, "IX_payments_provider_id");
        builder.HasIndex(e => e.TypeId, "IX_payments_type_id");

        builder.HasIndex(e => new { e.CustomerId, e.PatientId, e.Date }, "IX_payments_customer_id_patient_id_date");
        builder.HasIndex(e => new { e.CustomerId, e.ProviderId, e.Date }, "IX_payments_customer_id_provider_id_date");

        // ----------------------
        // Relationships
        // ----------------------
        builder.HasOne(d => d.CreatedByProvider)
            .WithMany(p => p.PaymentCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId);

        builder.HasOne(d => d.Currency)
            .WithMany(p => p.Payments)
            .HasForeignKey(d => d.CurrencyId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(d => d.Method)
            .WithMany(p => p.Payments)
            .HasForeignKey(d => d.MethodId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(d => d.ModifiedByProvider)
            .WithMany(p => p.PaymentModifiedByProviders)
            .HasForeignKey(d => d.ModifiedByProviderId);

        builder.HasOne(d => d.Patient)
            .WithMany(p => p.Payments)
            .HasForeignKey(d => d.PatientId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(d => d.Provider)
            .WithMany(p => p.PaymentProviders)
            .HasForeignKey(d => d.ProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(d => d.Type)
            .WithMany(p => p.Payments)
            .HasForeignKey(d => d.TypeId)
            .OnDelete(DeleteBehavior.ClientSetNull);
    }
}