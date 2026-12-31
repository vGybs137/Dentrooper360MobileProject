using System.Text.Json;
using Clinic.Contracts.Sync.Core.Push.Appointments;
using Clinic.Contracts.Sync.Core.Push.Patients;
using Clinic.Contracts.Sync.Core.Push.Persons;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Pull.Records;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Pull;

internal static class CorePullPayloadMapper
{
    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static bool HasTrustedAttribution(CorePullOutboxItem item) =>
        item.OperatorId is not null &&
        item.OperatorSessionId is not null &&
        !string.IsNullOrWhiteSpace(item.OperatorCoreId) &&
        item.OperatorCoreId != "-1";

    public static CorePushPersonPayload MapPerson(Person person, CorePullOutboxItem item)
    {
        return new CorePushPersonPayload
        {
            OperationId = item.Id.ToString("D"),
            MobileId = person.Id.ToString(),
            CoreId = person.CoreId,
            CreatedAt = person.CreatedAt,
            UpdatedAt = person.UpdatedAt,
            DeletedAt = person.DeletedAt,
            GenderId = OptionalCoreId(person.GenderId),
            BloodTypeId = OptionalCoreId(person.BloodTypeId),
            TitleId = OptionalCoreId(person.TitleId),
            FirstName = person.FirstName,
            FatherName = person.FatherName,
            LastName = person.LastName,
            BirthDate = person.BirthDate,
            Address = person.Address,
            CountryCode = person.CountryCode,
            PhoneNumber = person.PhoneNumber,
            EmailAddress = person.EmailAddress,
            IsActive = person.IsActive,
            ProfilePhoto = person.ProfilePhoto is { Length: > 0 }
                ? Convert.ToBase64String(person.ProfilePhoto)
                : null,
            OperatorId = item.OperatorId?.ToString("D"),
            OperatorCoreId = item.OperatorCoreId,
            OperatorSessionId = item.OperatorSessionId?.ToString("D"),
            BranchId = item.BranchId?.ToString("D")
        };
    }

    public static CorePushPatientPayload MapPatient(Patient patient, CorePullOutboxItem item)
    {
        return new CorePushPatientPayload
        {
            OperationId = item.Id.ToString("D"),
            MobileId = patient.Id.ToString(),
            CoreId = patient.CoreId,
            CreatedAt = patient.CreatedAt,
            UpdatedAt = patient.UpdatedAt,
            DeletedAt = patient.DeletedAt,
            PersonId = patient.PersonId.ToString(),
            CurrencyId = CoreSyncIdHelper.TryGetCoreId(patient.CurrencyId ?? string.Empty, out string currencyCoreId)
                ? currencyCoreId
                : null,
            IsVip = patient.IsVip,
            FileDate = patient.FileDate,
            ReferralSource = patient.ReferralSource,
            Balance = patient.Balance,
            OperatorId = item.OperatorId?.ToString("D"),
            OperatorCoreId = item.OperatorCoreId,
            OperatorSessionId = item.OperatorSessionId?.ToString("D"),
            BranchId = item.BranchId?.ToString("D")
        };
    }

    public static CorePushAppointmentPayload MapAppointment(Appointment appointment, CorePullOutboxItem item)
    {
        return new CorePushAppointmentPayload
        {
            OperationId = item.Id.ToString("D"),
            MobileId = appointment.Id.ToString(),
            CoreId = appointment.CoreId,
            CreatedAt = appointment.CreatedAt,
            UpdatedAt = appointment.UpdatedAt,
            DeletedAt = appointment.DeletedAt,
            ProviderId = CoreSyncIdHelper.TryGetCoreId(appointment.ProviderId, out string providerCoreId)
                ? providerCoreId
                : appointment.ProviderId,
            PatientId = appointment.PatientId?.ToString(),
            TypeId = CoreSyncIdHelper.TryGetCoreId(appointment.TypeId ?? string.Empty, out string typeCoreId)
                ? typeCoreId
                : null,
            LocationId = CoreSyncIdHelper.TryGetCoreId(appointment.LocationId ?? string.Empty, out string locationCoreId)
                ? locationCoreId
                : null,
            Subject = appointment.Subject,
            Status = appointment.Status,
            Description = appointment.Description,
            StartTime = appointment.StartTime,
            EndTime = appointment.EndTime,
            OperatorId = item.OperatorId?.ToString("D"),
            OperatorCoreId = item.OperatorCoreId,
            OperatorSessionId = item.OperatorSessionId?.ToString("D"),
            BranchId = item.BranchId?.ToString("D")
        };
    }

    public static TPayload? TryDeserialize<TPayload>(string? claimedPayload)
    {
        if (string.IsNullOrWhiteSpace(claimedPayload))
            return default;

        return JsonSerializer.Deserialize<TPayload>(claimedPayload, JsonOptions);
    }

    public static string Serialize<TPayload>(TPayload payload) =>
        JsonSerializer.Serialize(payload, JsonOptions);

    private static string? OptionalCoreId(string? id)
    {
        return CoreSyncIdHelper.TryGetCoreId(id ?? string.Empty, out string coreId) ? coreId : null;
    }
}
