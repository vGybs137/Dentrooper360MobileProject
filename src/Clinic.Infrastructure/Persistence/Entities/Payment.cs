using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class Payment : AuditEntity
{
    public Guid ProviderId { get; set; }
    public Guid PatientId { get; set; }
    public Guid MethodId { get; set; }
    public Guid CurrencyId { get; set; }
    public Guid TypeId { get; set; }

    public int AmountMinor { get; set; }

    public DateTimeOffset Date { get; set; }

    public string? Note { get; set; }


    public virtual Provider? CreatedByProvider { get; set; }
    public virtual Currency Currency { get; set; } = null!;
    public virtual PaymentMethod Method { get; set; } = null!;
    public virtual Provider? ModifiedByProvider { get; set; }
    public virtual Patient Patient { get; set; } = null!;
    public virtual Provider Provider { get; set; } = null!;
    public virtual PaymentType Type { get; set; } = null!;
}
