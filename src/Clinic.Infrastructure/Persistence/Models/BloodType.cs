using System;
using System.Collections.Generic;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class BloodType
{
    public string Id { get; set; } = null!;

    public string? CoreId { get; set; }

    public Guid CustomerId { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Person> People { get; set; } = [];
}
