using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;

namespace Clinic.Infrastructure.Persistence.Configurations;

public class PersonTableConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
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

        builder.Property(e => e.BloodTypeId)
            .HasMaxLength(450)
            .HasColumnName("blood_type_id");

        builder.Property(e => e.GenderId)
            .HasMaxLength(450)
            .HasColumnName("gender_id");

        builder.Property(e => e.TitleId)
            .HasMaxLength(450)
            .HasColumnName("title_id");

        // ============================================================
        // Audit Fields
        // ============================================================

        builder.Property(e => e.CreatedAt).HasColumnName("created_at");

        builder.Property(e => e.CreatedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("created_by_provider_id");

        builder.Property(e => e.DeletedAt).HasColumnName("deleted_at");

        builder.Property(e => e.DeletedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("deleted_by_provider_id");

        builder.Property(e => e.UpdatedAt).HasColumnName("updated_at");

        builder.Property(e => e.UpdatedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("updated_by_provider_id");

        builder.Property(e => e.LastSyncedAt)
            .HasColumnName("last_synced_at");

        builder.Property(e => e.LastModifiedAt)
            .HasColumnName("last_modified_at");

        // ============================================================
        // Business Fields
        // ============================================================

        builder.ToTable("persons");

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.Address)
            .HasMaxLength(450)
            .HasColumnName("address");

        builder.Property(e => e.BirthDate).HasColumnName("birth_date");

        builder.Property(e => e.CountryCode)
            .HasMaxLength(5)
            .IsUnicode(false)
            .HasColumnName("country_code");

        builder.Property(e => e.EmailAddress)
            .HasMaxLength(150)
            .IsUnicode(false)
            .HasColumnName("email_address");

        builder.Property(e => e.FatherName)
            .HasMaxLength(75)
            .HasColumnName("father_name");

        builder.Property(e => e.FirstName)
            .HasMaxLength(75)
            .HasColumnName("first_name");

        builder.Property(e => e.IsActive)
            .HasDefaultValue(true).HasAnnotation("Relational:DefaultConstraintName", "DF_persons_is_active")
            .HasColumnName("is_active");

        builder.Property(e => e.LastName)
            .HasMaxLength(75)
            .HasColumnName("last_name");

        builder.Property(e => e.PhoneNumber)
            .HasMaxLength(50)
            .IsUnicode(false)
            .HasColumnName("phone_number");

        builder.Property(e => e.ProfilePhoto).HasColumnName("profile_photo");

        builder.Property(e => e.ProfilePhotoUpdatedAt).HasColumnName("profile_photo_updated_at");

        // ============================================================
        // Indexes
        // ============================================================

        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_persons_customer_id_core_id")
            .IsUnique()
            .HasFilter("([core_id] IS NOT NULL)");

        // ============================================================
        // Relationships
        // ============================================================

        builder.HasOne(d => d.BloodType).WithMany(p => p.People)
            .HasForeignKey(d => d.BloodTypeId)
            .HasConstraintName("FK_persons_blood_type");

        builder.HasOne(d => d.CreatedByProvider).WithMany(p => p.PersonCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId)
            .HasConstraintName("FK_persons_created_by_provider");

        builder.HasOne(d => d.DeletedByProvider).WithMany(p => p.PersonDeletedByProviders)
            .HasForeignKey(d => d.DeletedByProviderId)
            .HasConstraintName("FK_persons_deleted_by_provider");

        builder.HasOne(d => d.Gender).WithMany(p => p.People)
            .HasForeignKey(d => d.GenderId)
            .HasConstraintName("FK_persons_gender");

        builder.HasOne(d => d.Title).WithMany(p => p.People)
            .HasForeignKey(d => d.TitleId)
            .HasConstraintName("FK_persons_title");

        builder.HasOne(d => d.UpdatedByProvider).WithMany(p => p.PersonUpdatedByProviders)
            .HasForeignKey(d => d.UpdatedByProviderId)
            .HasConstraintName("FK_persons_updated_by_provider");

        builder.HasData(new
        {
            Id = SyncServerScope.ServerPersonId,
            CustomerId = SyncServerScope.ServerCustomerId,
            CoreId = SyncServerScope.ServerCoreId,
            FirstName = "Server",
            IsActive = true,
            CreatedAt = SyncServerScope.ServerCreatedAt,
            LastSyncedAt = SyncServerScope.ServerCreatedAt,
            LastModifiedAt = SyncServerScope.ServerCreatedAt
        });
    }
}
