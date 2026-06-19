using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;
using Clinic.Infrastructure.Persistence.Extensions;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class CurrencyTableConfig : IEntityTypeConfiguration<Currency>
{
  public void Configure(EntityTypeBuilder<Currency> builder)
  {
    builder.ToTable("currencies");

    builder.MapSyncableEntity();

    // ----------------------
    // Business columns
    // ----------------------
    builder.Property(e => e.Decimals)
        .HasColumnName("decimals");
    builder.Property(e => e.Symbol)
        .HasMaxLength(50)
        .HasColumnName("symbol");
  }
}