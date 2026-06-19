using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;
using Clinic.Infrastructure.Persistence.Extensions;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class PersonTableConfig : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("persons");

        builder.MapAuditableEntity();

        // ----------------------
        // Business columns
        // ----------------------
        builder.Property(e => e.GenderId)
            .HasColumnName("gender_id");
        builder.Property(e => e.TitleId)
            .HasColumnName("title_id");
        builder.Property(e => e.BloodTypeId)
            .HasColumnName("blood_type_id");

        builder.Property(e => e.FirstName)
            .HasMaxLength(75)
            .HasColumnName("first_name");
        builder.Property(e => e.FatherName)
            .HasMaxLength(75)
            .HasColumnName("father_name");
        builder.Property(e => e.LastName)
            .HasMaxLength(75)
            .HasColumnName("last_name");

        builder.Property(e => e.BirthDate)
            .HasColumnName("birth_date");

        builder.Property(e => e.Address)
            .HasMaxLength(250)
            .HasColumnName("address");
        builder.Property(e => e.CountryCode)
            .HasMaxLength(50)
            .HasColumnName("country_code");
        builder.Property(e => e.PhoneNumber)
            .HasMaxLength(50)
            .HasColumnName("phone_number");
        builder.Property(e => e.EmailAddress)
            .HasMaxLength(150)
            .HasColumnName("email_address");

        builder.Property(e => e.IsActive)
            .HasColumnName("is_active");

        builder.Property(e => e.ProfilePhoto)
            .HasColumnName("profile_photo");

        // ----------------------
        //  Query indexes
        // ----------------------
        builder.HasIndex(e => e.BloodTypeId, "IX_persons_blood_type_id");
        builder.HasIndex(e => e.CreatedByProviderId, "IX_persons_created_by_provider_id");
        builder.HasIndex(e => e.GenderId, "IX_persons_gender_id");
        builder.HasIndex(e => e.ModifiedByProviderId, "IX_persons_modified_by_provider_id");
        builder.HasIndex(e => e.TitleId, "IX_persons_title_id");

        builder.HasIndex(e => new { e.CustomerId, e.PhoneNumber }, "IX_persons_customer_id_phone_number");

        // ----------------------
        //  Relationships
        // ----------------------
        builder.HasOne(d => d.BloodType)
            .WithMany(p => p.People)
            .HasForeignKey(d => d.BloodTypeId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(d => d.CreatedByProvider)
            .WithMany(p => p.PersonCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId);

        builder.HasOne(d => d.Gender)
            .WithMany(p => p.People)
            .HasForeignKey(d => d.GenderId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(d => d.ModifiedByProvider)
            .WithMany(p => p.PersonModifiedByProviders)
            .HasForeignKey(d => d.ModifiedByProviderId);

        builder.HasOne(d => d.Title)
            .WithMany(p => p.People)
            .HasForeignKey(d => d.TitleId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}