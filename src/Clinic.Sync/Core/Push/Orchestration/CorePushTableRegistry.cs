using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Tables.Titles;
namespace Clinic.Sync.Core.Push.Orchestration;

public sealed class CorePushTableRegistry
{
    public static IReadOnlyList<CorePushTableDefinition> TableDefinitions { get; } =
    [
        // new CorePushTableDefinition(
        //     SyncTableDefinitions.BloodTypes),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.Genders),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.Locations),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.Currencies),

        new CorePushTableDefinition(
            SyncTableDefinitions.Titles,
            typeof(CorePushTitlePayload),
            typeof(CorePushTitlePayloadValidator),
            typeof(CorePushTitleTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushTitleSyncEntity>)),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.AppointmentTypes),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.ServiceStatuses),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.PaymentMethods),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.PaymentTypes),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.PaymentStatuses),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.Persons),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.Providers),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.Patients),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.Appointments),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.Services),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.Payments),

        // new CorePushTableDefinition(
        //     SyncTableDefinitions.Recalls)
    ];

    public static IReadOnlyList<CorePushTableDefinition> OrderedTableDefinitions { get; } =
        [.. TableDefinitions.OrderBy(table => table.Definition.Order)];
}
