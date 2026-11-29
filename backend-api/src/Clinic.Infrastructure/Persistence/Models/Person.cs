using System;
using System.Collections.Generic;

using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class Person : IAuditableEntity, IGuidKeyedEntity
{
    public Guid Id { get; set; }

    public string? CoreId { get; set; }

    public Guid CustomerId { get; set; }

    public string? GenderId { get; set; }

    public string? BloodTypeId { get; set; }

    public string? TitleId { get; set; }

    public string? FirstName { get; set; }

    public string? FatherName { get; set; }

    public string? LastName { get; set; }

    public DateOnly? BirthDate { get; set; }

    public string? Address { get; set; }

    public string? CountryCode { get; set; }

    public string? PhoneNumber { get; set; }

    public string? EmailAddress { get; set; }

    public bool IsActive { get; set; }

    public byte[]? ProfilePhoto { get; set; }

    /// <summary>
    /// Set when a sync payload explicitly supplies or clears the photo.
    /// Null means no photo decision has been applied, so historical backfill may fill it.
    /// </summary>
    public DateTimeOffset? ProfilePhotoUpdatedAt { get; set; }

    public string? CreatedByProviderId { get; set; }

    public string? UpdatedByProviderId { get; set; }

    public string? DeletedByProviderId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public DateTimeOffset LastSyncedAt { get; set; }

    public DateTimeOffset LastModifiedAt { get; set; }

    public virtual BloodType? BloodType { get; set; }

    public virtual Provider? CreatedByProvider { get; set; }

    public virtual Provider? DeletedByProvider { get; set; }

    public virtual Gender? Gender { get; set; }

    public virtual ICollection<Patient> Patients { get; set; } = [];

    public virtual ICollection<Provider> Providers { get; set; } = [];

    public virtual Title? Title { get; set; }

    public virtual Provider? UpdatedByProvider { get; set; }
}
