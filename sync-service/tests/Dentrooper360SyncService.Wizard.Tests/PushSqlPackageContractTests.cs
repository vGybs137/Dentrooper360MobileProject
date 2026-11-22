using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

public class PushSqlPackageContractTests
{
    [Theory]
    [InlineData("08_SP_ClaimPushPersons.sql", "TB_Person")]
    [InlineData("10_SP_ClaimPushPatients.sql", "TB_Patient")]
    [InlineData("11_SP_ClaimPushAppointments.sql", "TB_Appointments")]
    public void Claim_scripts_allocate_SourceID_with_NEWID_when_missing(string fileName, string coreTable)
    {
        var sql = File.ReadAllText(Path.Combine(ShippedSqlDirectory(), fileName));

        Assert.Contains("SET SourceID = CONVERT(NVARCHAR(36), NEWID())", sql, StringComparison.Ordinal);
        Assert.Contains(coreTable, sql, StringComparison.Ordinal);
        Assert.Contains("NULLIF(LTRIM(RTRIM(", sql, StringComparison.Ordinal);
        Assert.Contains("SourceID", sql, StringComparison.Ordinal);
        Assert.Contains("mobile_id", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("02_SP_ApplyPatientSync.sql")]
    [InlineData("03_SP_ApplyPersonSync.sql")]
    [InlineData("04_SP_ApplyAppointmentSync.sql")]
    public void Apply_scripts_suppress_outbox_echoes(string fileName)
    {
        var sql = File.ReadAllText(Path.Combine(ShippedSqlDirectory(), fileName));

        Assert.Contains("sp_set_session_context @key = N'sync.suppress_outbox', @value = 1", sql, StringComparison.Ordinal);
        Assert.Contains("sp_set_session_context @key = N'sync.suppress_outbox', @value = NULL", sql, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("25_TR_TB_Location_SyncPushOutbox.sql", "TR_TB_Location_SyncPushOutbox")]
    [InlineData("26_TR_TB_Person_SyncPushOutbox.sql", "TR_TB_Person_SyncPushOutbox")]
    [InlineData("27_TR_TB_Provider_SyncPushOutbox.sql", "TR_TB_Provider_SyncPushOutbox")]
    [InlineData("28_TR_TB_Patient_SyncPushOutbox.sql", "TR_TB_Patient_SyncPushOutbox")]
    [InlineData("29_TR_TB_Appointments_SyncPushOutbox.sql", "TR_TB_Appointments_SyncPushOutbox")]
    public void Confirmed_core_triggers_are_separate_scripts(string fileName, string triggerName)
    {
        var sql = File.ReadAllText(Path.Combine(ShippedSqlDirectory(), fileName));

        Assert.Contains($"CREATE TRIGGER dbo.{triggerName}", sql, StringComparison.Ordinal);
        Assert.Contains("SESSION_CONTEXT(N'sync.suppress_outbox')", sql, StringComparison.Ordinal);
        Assert.Equal(1, sql.Split("CREATE TRIGGER").Length - 1);
    }

    [Theory]
    [InlineData("42_SP_FirstSyncBloodTypes.sql")]
    [InlineData("43_SP_FirstSyncGenders.sql")]
    [InlineData("44_SP_FirstSyncLocations.sql")]
    [InlineData("45_SP_FirstSyncCurrencies.sql")]
    [InlineData("46_SP_FirstSyncTitles.sql")]
    [InlineData("47_SP_FirstSyncAppointmentTypes.sql")]
    [InlineData("48_SP_FirstSyncServiceStatuses.sql")]
    [InlineData("49_SP_FirstSyncPaymentMethods.sql")]
    [InlineData("50_SP_FirstSyncPaymentTypes.sql")]
    [InlineData("51_SP_FirstSyncPersons.sql")]
    [InlineData("52_SP_FirstSyncProviders.sql")]
    [InlineData("53_SP_FirstSyncProviderWorkingHours.sql")]
    [InlineData("54_SP_FirstSyncPatients.sql")]
    [InlineData("55_SP_FirstSyncAppointments.sql")]
    [InlineData("56_SP_FirstSyncServices.sql")]
    [InlineData("57_SP_FirstSyncPayments.sql")]
    [InlineData("58_SP_FirstSyncRecalls.sql")]
    public void FirstSync_scripts_page_core_tables_without_outbox(string fileName)
    {
        var sql = File.ReadAllText(Path.Combine(ShippedSqlDirectory(), fileName));

        Assert.DoesNotContain("TB_SyncPushOutbox", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@AfterKey NVARCHAR(150) = NULL", sql, StringComparison.Ordinal);
        Assert.Contains("OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY", sql, StringComparison.Ordinal);
        Assert.DoesNotContain("@Offset", sql, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("51_SP_FirstSyncPersons.sql", "TB_Person")]
    [InlineData("54_SP_FirstSyncPatients.sql", "TB_Patient")]
    [InlineData("55_SP_FirstSyncAppointments.sql", "TB_Appointments")]
    public void FirstSync_scripts_allocate_SourceID_with_NEWID_when_missing(string fileName, string coreTable)
    {
        var sql = File.ReadAllText(Path.Combine(ShippedSqlDirectory(), fileName));

        Assert.Contains("SET SourceID = CONVERT(NVARCHAR(36), NEWID())", sql, StringComparison.Ordinal);
        Assert.Contains(coreTable, sql, StringComparison.Ordinal);
        Assert.Contains("sp_set_session_context @key = N'sync.suppress_outbox'", sql, StringComparison.Ordinal);
        Assert.Contains("mobile_id", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static string ShippedSqlDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var sql = Path.Combine(directory.FullName, "src", "Dentrooper360SyncService.Wizard", "sql");
            if (File.Exists(Path.Combine(sql, "procedures.txt")))
            {
                return sql;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("The shipped SQL procedure package was not found.");
    }
}
