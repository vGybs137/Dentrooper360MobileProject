using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;
using Clinic.Infrastructure.Persistence.Extensions;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class ProviderTableConfig : IEntityTypeConfiguration<Provider>
{
    public void Configure(EntityTypeBuilder<Provider> builder)
    {
        builder.ToTable("providers");

        builder.MapAuditableEntity();

        // ----------------------
        // Business columns
        // ----------------------
        builder.Property(e => e.PersonId)
            .HasColumnName("person_id");
        builder.Property(e => e.RoleId)
            .HasColumnName("role_id");

        builder.Property(e => e.Username)
            .HasMaxLength(15)
            .HasColumnName("username");
        builder.Property(e => e.Password)
            .IsUnicode(false)
            .HasColumnName("password");

        builder.Property(e => e.Color)
            .HasColumnName("color");

        builder.Property(p => p.CalendarStartTime)
            .HasColumnName("calendar_start_time")
            .HasColumnType("time")
            .HasDefaultValue(new TimeOnly(8, 0))
            .IsRequired();
        builder.Property(p => p.CalendarEndTime)
            .HasColumnName("calendar_end_time")
            .HasColumnType("time")
            .HasDefaultValue(new TimeOnly(18, 0))
            .IsRequired();


        // ----------------------
        // Query indexes
        // ----------------------
        builder.HasIndex(e => new { e.CustomerId, e.Username }, "IX_providers_customer_id_username")
            .IsUnique();
        builder.HasIndex(e => e.PersonId, "IX_providers_person_id")
            .IsUnique();
        builder.HasIndex(e => e.RoleId, "IX_providers_role_id");

        // ----------------------
        // Relationships
        // ----------------------
        builder.HasOne(d => d.Person)
            .WithOne(p => p.Provider)
            .HasForeignKey<Provider>(d => d.PersonId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(d => d.Role)
            .WithMany(p => p.Providers)
            .HasForeignKey(d => d.RoleId)
            .OnDelete(DeleteBehavior.ClientSetNull);
    }
}