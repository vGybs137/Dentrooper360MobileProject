using Dentrooper360SyncService.Worker.Sync.Common.Tables;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class SyncTableNamesTests
{
    [Fact]
    public void CorePush_lists_fifteen_tables_in_api_dependency_order()
    {
        Assert.Equal(
            [
                "locations",
                "currencies",
                "customer_default_currencies",
                "appointment_types",
                "service_statuses",
                "payment_methods",
                "payment_types",
                "persons",
                "providers",
                "provider_working_hours",
                "patients",
                "appointments",
                "services",
                "payments",
                "recalls",
            ],
            SyncTableNames.CorePush);

        Assert.Equal(250, SyncTableNames.CorePushLimit);
        Assert.Equal(SyncTableNames.CorePullLimit, SyncTableNames.CorePushLimit);
    }

    [Fact]
    public void CorePull_remains_persons_patients_appointments()
    {
        Assert.Equal(
            [
                SyncTableNames.Persons,
                SyncTableNames.Patients,
                SyncTableNames.Appointments,
            ],
            SyncTableNames.CorePull);
    }
}
