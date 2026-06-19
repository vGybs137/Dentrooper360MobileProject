using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;
using Clinic.Infrastructure.Persistence.Extensions;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class BloodTypeTableConfig : IEntityTypeConfiguration<BloodType>
{
  public void Configure(EntityTypeBuilder<BloodType> builder)
  {
    builder.ToTable("blood_types");

    builder.MapSyncableEntity();

    // ----------------------
    // Business columns
    // ----------------------
    builder.Property(e => e.Name)
        .HasMaxLength(250)
        .HasColumnName("name");
  }
}