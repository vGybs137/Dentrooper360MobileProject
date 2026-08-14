namespace Clinic.Domain;

public interface IStringKeyedEntity
{
    string Id { get; set; }

    Guid CustomerId { get; set; }
}
