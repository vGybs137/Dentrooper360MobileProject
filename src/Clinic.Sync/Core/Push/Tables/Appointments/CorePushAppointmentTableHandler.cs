using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Appointments;

public sealed class CorePushAppointmentTableHandler(
    IValidator<CorePushAppointmentPayload> validator,
    ICorePushSyncTableRepository<CorePushAppointmentSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushAppointmentPayload, CorePushAppointmentSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushAppointmentSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.Appointments;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushAppointmentPayload record, List<CorePushAppointmentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushAppointmentPayload record, List<CorePushAppointmentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushAppointmentPayload record, List<CorePushAppointmentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(new CorePushAppointmentSyncEntity
        {
            Id = Guid.Parse(record.MobileId!),
            CoreId = StringNormalizer.Normalize(record.CoreId!),
            ProviderId = string.Empty,
            Subject = string.Empty,
            Status = string.Empty,
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushAppointmentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushAppointmentSyncEntity Map(CorePushSyncContext context, CorePushAppointmentPayload record, SyncEntityOperation operation)
    {
        return new CorePushAppointmentSyncEntity
        {
            Id = Guid.Parse(record.MobileId!),
            CoreId = StringNormalizer.Normalize(record.CoreId!),
            ProviderId = CoreSyncIdHelper.BuildId(context.CustomerId, StringNormalizer.Normalize(record.ProviderId!)),
            PatientId = string.IsNullOrWhiteSpace(record.PatientId) ? null : Guid.Parse(record.PatientId),
            TypeId = BuildOptionalLookupId(context.CustomerId, record.TypeId),
            LocationId = BuildOptionalLookupId(context.CustomerId, record.LocationId),
            Subject = StringNormalizer.Capitalize(record.Subject!),
            Status = StringNormalizer.NormalizeOptional(record.Status) ?? "New",
            Description = StringNormalizer.NormalizeOptional(record.Description),
            StartTime = record.StartTime!.Value,
            EndTime = record.EndTime!.Value,
            Operation = operation
        };
    }

    private static string? BuildOptionalLookupId(Guid customerId, string? coreId)
    {
        var normalizedCoreId = StringNormalizer.NormalizeOptional(coreId);

        return normalizedCoreId is null
            ? null
            : CoreSyncIdHelper.BuildId(customerId, normalizedCoreId);
    }
}
