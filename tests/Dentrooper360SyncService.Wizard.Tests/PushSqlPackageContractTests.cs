using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

public class PushSqlPackageContractTests
{
    [Theory]
    [InlineData("09_SP_ClaimPushPersons.sql", "TB_Person")]
    [InlineData("11_SP_ClaimPushPatients.sql", "TB_Patient")]
    [InlineData("12_SP_ClaimPushAppointments.sql", "TB_Appointments")]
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

    [Fact]
    public void Trigger_script_covers_confirmed_core_tables_only()
    {
        var sql = File.ReadAllText(Path.Combine(ShippedSqlDirectory(), "06_TR_SyncPushOutbox.sql"));

        Assert.Contains("TR_TB_Location_SyncPushOutbox", sql, StringComparison.Ordinal);
        Assert.Contains("TR_TB_Person_SyncPushOutbox", sql, StringComparison.Ordinal);
        Assert.Contains("TR_TB_Provider_SyncPushOutbox", sql, StringComparison.Ordinal);
        Assert.Contains("TR_TB_Patient_SyncPushOutbox", sql, StringComparison.Ordinal);
        Assert.Contains("TR_TB_Appointments_SyncPushOutbox", sql, StringComparison.Ordinal);
        Assert.Contains("SESSION_CONTEXT(N'sync.suppress_outbox')", sql, StringComparison.Ordinal);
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
