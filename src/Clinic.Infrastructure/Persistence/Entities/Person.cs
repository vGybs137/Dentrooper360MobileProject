using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class Person : AuditEntity
{
    public Guid? GenderId { get; set; }
    public Guid? TitleId { get; set; }
    public Guid? BloodTypeId { get; set; }

    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? FatherName { get; set; }

    public DateTimeOffset? BirthDate { get; set; }

    public string? Address { get; set; }
    public string? CountryCode { get; set; }
    public string? PhoneNumber { get; set; }
    public string? EmailAddress { get; set; }

    public bool IsActive { get; set; }

    public byte[]? ProfilePhoto { get; set; }


    public virtual BloodType? BloodType { get; set; }
    public virtual Provider? CreatedByProvider { get; set; }
    public virtual Gender? Gender { get; set; }
    public virtual Provider? ModifiedByProvider { get; set; }
    public virtual Patient? Patient { get; set; }
    public virtual Provider? Provider { get; set; }
    public virtual Title? Title { get; set; }
}
