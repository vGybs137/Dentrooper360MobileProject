using System;
using System.Collections.Generic;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class Currency
{
    public string Id { get; set; } = null!;

    public string? CoreId { get; set; }

    public Guid CustomerId { get; set; }

    public string Symbol { get; set; } = null!;

    public int? Decimals { get; set; }

    public virtual ICollection<Patient> Patients { get; set; } = [];

    public virtual ICollection<Payment> Payments { get; set; } = [];
}
