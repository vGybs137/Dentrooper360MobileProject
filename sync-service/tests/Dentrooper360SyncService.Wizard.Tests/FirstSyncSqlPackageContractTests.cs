using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

public sealed class FirstSyncSqlPackageContractTests
{
    public static TheoryData<string> FirstSyncScripts =>
    [
        "44_SP_FirstSyncLocations.sql",
        "45_SP_FirstSyncCurrencies.sql",
        "47_SP_FirstSyncAppointmentTypes.sql",
        "48_SP_FirstSyncServiceStatuses.sql",
        "49_SP_FirstSyncPaymentMethods.sql",
        "50_SP_FirstSyncPaymentTypes.sql",
        "51_SP_FirstSyncPersons.sql",
        "52_SP_FirstSyncProviders.sql",
        "53_SP_FirstSyncProviderWorkingHours.sql",
        "54_SP_FirstSyncPatients.sql",
        "55_SP_FirstSyncAppointments.sql",
        "56_SP_FirstSyncServices.sql",
        "57_SP_FirstSyncPayments.sql",
        "58_SP_FirstSyncRecalls.sql",
    ];

    [Theory]
    [MemberData(nameof(FirstSyncScripts))]
    public void FirstSync_scripts_require_Offset_and_Limit(string fileName)
    {
        var sql = File.ReadAllText(Path.Combine(ShippedSqlDirectory(), fileName));

        Assert.Contains("@AfterKey NVARCHAR(150) = NULL", sql, StringComparison.Ordinal);
        Assert.Contains("@Limit    INT", sql, StringComparison.Ordinal);
        Assert.Contains("OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY", sql, StringComparison.Ordinal);
        Assert.DoesNotContain("@Offset", sql, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(FirstSyncScripts))]
    public void FirstSync_scripts_do_not_reference_TB_SyncPushOutbox(string fileName)
    {
        var sql = File.ReadAllText(Path.Combine(ShippedSqlDirectory(), fileName));

        Assert.DoesNotContain("TB_SyncPushOutbox", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("51_SP_FirstSyncPersons.sql", "TB_Person")]
    [InlineData("54_SP_FirstSyncPatients.sql", "TB_Patient")]
    [InlineData("55_SP_FirstSyncAppointments.sql", "TB_Appointments")]
    public void FirstSync_allocator_scripts_assign_SourceID_with_NEWID(string fileName, string coreTable)
    {
        var sql = File.ReadAllText(Path.Combine(ShippedSqlDirectory(), fileName));

        Assert.Contains("SET SourceID = CONVERT(NVARCHAR(36), NEWID())", sql, StringComparison.Ordinal);
        Assert.Contains(coreTable, sql, StringComparison.Ordinal);
        Assert.Contains("sp_set_session_context @key = N'sync.suppress_outbox', @value = 1", sql, StringComparison.Ordinal);
        Assert.Contains("sp_set_session_context @key = N'sync.suppress_outbox', @value = NULL", sql, StringComparison.Ordinal);
        Assert.Contains("mobile_id", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Persons_first_sync_does_not_read_or_encode_the_photo()
    {
        var sql = File.ReadAllText(Path.Combine(ShippedSqlDirectory(), "51_SP_FirstSyncPersons.sql"));

        Assert.DoesNotContain("xs:base64Binary", sql, StringComparison.Ordinal);
        Assert.DoesNotContain("p.Photo", sql, StringComparison.Ordinal);
        Assert.Contains("CAST(NULL AS NVARCHAR(MAX)) AS profile_photo", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void Person_photo_script_returns_binary_and_pages_by_key()
    {
        var sql = File.ReadAllText(Path.Combine(ShippedSqlDirectory(), "59_SP_FirstSyncPersonPhotos.sql"));

        Assert.Contains("@AfterKey NVARCHAR(150) = NULL", sql, StringComparison.Ordinal);
        Assert.Contains("@Limit    INT", sql, StringComparison.Ordinal);
        Assert.Contains("p.Photo AS photo", sql, StringComparison.Ordinal);
        Assert.DoesNotContain("xs:base64Binary", sql, StringComparison.Ordinal);
        Assert.Contains("OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void Claim_persons_marks_an_explicit_photo_decision()
    {
        var sql = File.ReadAllText(Path.Combine(ShippedSqlDirectory(), "08_SP_ClaimPushPersons.sql"));

        Assert.Contains("profile_photo_specified", sql, StringComparison.Ordinal);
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
