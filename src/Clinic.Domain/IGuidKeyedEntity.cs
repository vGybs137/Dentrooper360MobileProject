namespace Clinic.Domain;

public interface IGuidKeyedEntity
{
    Guid Id { get; set; }

    Guid CustomerId { get; set; }
}
