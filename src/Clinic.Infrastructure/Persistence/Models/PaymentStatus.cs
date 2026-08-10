using System;
using System.Collections.Generic;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class PaymentStatus
{
    public string Id { get; set; } = null!;

    public Guid CustomerId { get; set; }

    public string? CoreId { get; set; }

    public string NameEn { get; set; } = null!;

    public string? NameAr { get; set; }

    public string? NameFr { get; set; }

    public virtual ICollection<Payment> Payments { get; set; } = [];
}
