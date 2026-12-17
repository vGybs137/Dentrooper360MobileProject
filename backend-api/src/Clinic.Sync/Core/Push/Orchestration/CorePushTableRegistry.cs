using Clinic.Contracts.Sync.Core.Push.Appointments;
using Clinic.Contracts.Sync.Core.Push.AppointmentTypes;
using Clinic.Contracts.Sync.Core.Push.BloodTypes;
using Clinic.Contracts.Sync.Core.Push.Currencies;
using Clinic.Contracts.Sync.Core.Push.CustomerDefaultCurrencies;
using Clinic.Contracts.Sync.Core.Push.Genders;
using Clinic.Contracts.Sync.Core.Push.Locations;
using Clinic.Contracts.Sync.Core.Push.Patients;
using Clinic.Contracts.Sync.Core.Push.PaymentMethods;
using Clinic.Contracts.Sync.Core.Push.Payments;
using Clinic.Contracts.Sync.Core.Push.PaymentTypes;
using Clinic.Contracts.Sync.Core.Push.Persons;
using Clinic.Contracts.Sync.Core.Push.Providers;
using Clinic.Contracts.Sync.Core.Push.ProviderWorkingHours;
using Clinic.Contracts.Sync.Core.Push.Recalls;
using Clinic.Contracts.Sync.Core.Push.Services;
using Clinic.Contracts.Sync.Core.Push.ServiceStatuses;
using Clinic.Contracts.Sync.Core.Push.Titles;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Tables.Appointments;
using Clinic.Sync.Core.Push.Tables.AppointmentTypes;
using Clinic.Sync.Core.Push.Tables.BloodTypes;
using Clinic.Sync.Core.Push.Tables.Currencies;
using Clinic.Sync.Core.Push.Tables.CustomerDefaultCurrencies;
using Clinic.Sync.Core.Push.Tables.Genders;
using Clinic.Sync.Core.Push.Tables.Locations;
using Clinic.Sync.Core.Push.Tables.Patients;
using Clinic.Sync.Core.Push.Tables.PaymentMethods;
using Clinic.Sync.Core.Push.Tables.Payments;
using Clinic.Sync.Core.Push.Tables.PaymentTypes;
using Clinic.Sync.Core.Push.Tables.Persons;
using Clinic.Sync.Core.Push.Tables.Providers;
using Clinic.Sync.Core.Push.Tables.ProviderWorkingHours;
using Clinic.Sync.Core.Push.Tables.Recalls;
using Clinic.Sync.Core.Push.Tables.Services;
using Clinic.Sync.Core.Push.Tables.ServiceStatuses;
using Clinic.Sync.Core.Push.Tables.Titles;

namespace Clinic.Sync.Core.Push.Orchestration;

public sealed class CorePushTableRegistry
{
    public static IReadOnlyList<CorePushTableDefinition> TableDefinitions { get; } =
    [
        new CorePushTableDefinition(
            SyncTableDefinitions.BloodTypes,
            typeof(CorePushBloodTypePayload),
            typeof(CorePushBloodTypePayloadValidator),
            typeof(CorePushBloodTypeTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushBloodTypeSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.Genders,
            typeof(CorePushGenderPayload),
            typeof(CorePushGenderPayloadValidator),
            typeof(CorePushGenderTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushGenderSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.Locations,
            typeof(CorePushLocationPayload),
            typeof(CorePushLocationPayloadValidator),
            typeof(CorePushLocationTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushLocationSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.Currencies,
            typeof(CorePushCurrencyPayload),
            typeof(CorePushCurrencyPayloadValidator),
            typeof(CorePushCurrencyTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushCurrencySyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.CustomerDefaultCurrencies,
            typeof(CorePushCustomerDefaultCurrencyPayload),
            typeof(CorePushCustomerDefaultCurrencyPayloadValidator),
            typeof(CorePushCustomerDefaultCurrencyTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushCustomerDefaultCurrencySyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.Titles,
            typeof(CorePushTitlePayload),
            typeof(CorePushTitlePayloadValidator),
            typeof(CorePushTitleTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushTitleSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.AppointmentTypes,
            typeof(CorePushAppointmentTypePayload),
            typeof(CorePushAppointmentTypePayloadValidator),
            typeof(CorePushAppointmentTypeTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushAppointmentTypeSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.ServiceStatuses,
            typeof(CorePushServiceStatusPayload),
            typeof(CorePushServiceStatusPayloadValidator),
            typeof(CorePushServiceStatusTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushServiceStatusSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.PaymentMethods,
            typeof(CorePushPaymentMethodPayload),
            typeof(CorePushPaymentMethodPayloadValidator),
            typeof(CorePushPaymentMethodTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushPaymentMethodSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.PaymentTypes,
            typeof(CorePushPaymentTypePayload),
            typeof(CorePushPaymentTypePayloadValidator),
            typeof(CorePushPaymentTypeTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushPaymentTypeSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.Persons,
            typeof(CorePushPersonPayload),
            typeof(CorePushPersonPayloadValidator),
            typeof(CorePushPersonTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushPersonSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.Providers,
            typeof(CorePushProviderPayload),
            typeof(CorePushProviderPayloadValidator),
            typeof(CorePushProviderTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushProviderSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.ProviderWorkingHours,
            typeof(CorePushProviderWorkingHoursPayload),
            typeof(CorePushProviderWorkingHoursPayloadValidator),
            typeof(CorePushProviderWorkingHoursTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushProviderWorkingHoursSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.Patients,
            typeof(CorePushPatientPayload),
            typeof(CorePushPatientPayloadValidator),
            typeof(CorePushPatientTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushPatientSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.Appointments,
            typeof(CorePushAppointmentPayload),
            typeof(CorePushAppointmentPayloadValidator),
            typeof(CorePushAppointmentTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushAppointmentSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.Services,
            typeof(CorePushServicePayload),
            typeof(CorePushServicePayloadValidator),
            typeof(CorePushServiceTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushServiceSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.Payments,
            typeof(CorePushPaymentPayload),
            typeof(CorePushPaymentPayloadValidator),
            typeof(CorePushPaymentTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushPaymentSyncEntity>)),

        new CorePushTableDefinition(
            SyncTableDefinitions.Recalls,
            typeof(CorePushRecallPayload),
            typeof(CorePushRecallPayloadValidator),
            typeof(CorePushRecallTableHandler),
            typeof(ICorePushSyncTableRepository<CorePushRecallSyncEntity>))
    ];

    public static IReadOnlyList<CorePushTableDefinition> OrderedTableDefinitions { get; } =
        [.. TableDefinitions.OrderBy(table => table.Definition.Order)];
}
