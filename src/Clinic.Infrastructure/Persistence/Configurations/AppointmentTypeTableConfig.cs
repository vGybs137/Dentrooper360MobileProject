using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;
using Clinic.Infrastructure.Persistence.Extensions;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class AppointmentTypeTableConfig : IEntityTypeConfiguration<AppointmentType>
{
    public void Configure(EntityTypeBuilder<AppointmentType> builder)
    {
        builder.ToTable("appointment_types");

        builder.MapSyncableEntity();

        // ----------------------
        // Business columns
        // ----------------------
        builder.Property(e => e.NameEn)
            .HasMaxLength(250)
            .HasColumnName("name_en");
        builder.Property(e => e.NameAr)
            .HasMaxLength(250)
            .HasColumnName("name_ar");
        builder.Property(e => e.NameFr)
            .HasMaxLength(250)
            .HasColumnName("name_fr");

        builder.Property(e => e.Color)
            .HasColumnName("color");
    }
}