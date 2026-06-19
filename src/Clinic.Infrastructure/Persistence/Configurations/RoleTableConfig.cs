using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;
using Clinic.Infrastructure.Persistence.Extensions;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class RoleTableConfig : IEntityTypeConfiguration<Role>
{
  public void Configure(EntityTypeBuilder<Role> builder)
  {
    builder.ToTable("roles");

    builder.MapSyncableEntity();

    // ----------------------
    //  Business columns
    // ----------------------
    builder.Property(e => e.Name)
        .HasMaxLength(250)
        .HasColumnName("name");
  }
}