using System;
using System.Collections.Generic;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class AppointmentType
{
    public string Id { get; set; } = null!;

    public string? CoreId { get; set; }

    public Guid CustomerId { get; set; }

    public string NameEn { get; set; } = null!;

    public string? NameAr { get; set; }

    public string? NameFr { get; set; }

    public int? Color { get; set; }

    public virtual ICollection<Appointment> Appointments { get; set; } = [];
}
