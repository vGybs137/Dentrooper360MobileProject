using System.Diagnostics;
using System.Text.RegularExpressions;
using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync;
using Dentrooper360SyncService.Worker.Clinic.Contracts.PersonPhotos;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Push;
using Dentrooper360SyncService.Worker.Sync.Common.Tables;
using Dentrooper360SyncService.Worker.Data;
using Dentrooper360SyncService.Worker.Sync.Core.PersonPhotos;
using Dentrooper360SyncService.Sync.Registry;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

/// <summary>
/// Runs the person and photo procedures against a local test copy, not Dental_db_Temp.
/// </summary>
public sealed class PersonPhotoSqlServerWorkflowTests
{
    private const string DatabaseName = "Dentrooper360_Core_PhotoTest";
    private const int PersonCount = 50_000;
    private const int SmallPhotoCount = 200;

    private static readonly Guid CustomerId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Fact]
    public async Task Fifty_thousand_persons_sync_photos_and_resume_after_a_failed_batch()
    {
        string connectionString = await CreateDatabaseAsync();
        await CreatePersonTableAsync(connectionString);
        await DeployProceduresAsync(connectionString);
        int oversizedPersonId = await SeedPersonsAsync(connectionString);

        var pageTimings = new List<long>();
        int read = 0;
        string? afterKey = null;
        var seen = new HashSet<string>();
        while (true)
        {
            var page = await ReadPersonPageAsync(connectionString, afterKey, SyncTableNames.CoreFirstSyncLimit);
            pageTimings.Add(page.ElapsedMilliseconds);
            Assert.True(page.ElapsedMilliseconds < 30_000, $"Person page exceeded 30 seconds ({page.ElapsedMilliseconds} ms).");
            if (page.Rows.Count == 0)
                break;

            foreach (var row in page.Rows)
            {
                Assert.True(row.PhotoIsNull);
                Assert.False(string.IsNullOrWhiteSpace(row.MobileId));
                Assert.True(seen.Add(row.CoreId));
            }

            read += page.Rows.Count;
            afterKey = page.Rows[^1].CoreId;
            Assert.Equal(SyncTableNames.CoreFirstSyncLimit, page.Rows.Count);
        }

        Assert.Equal(PersonCount, read);
        Assert.Equal(PersonCount, seen.Count);
        Assert.Equal(51, pageTimings.Count);

        int photos = 0;
        string? photoKey = null;
        var photoIds = new List<string>();
        while (true)
        {
            var page = await ReadPhotoPageAsync(connectionString, photoKey, PersonPhotoBatchPlanner.MaxPhotosPerRead);
            if (page.Count == 0)
                break;

            photos += page.Count;
            photoIds.AddRange(page);
            photoKey = page[^1];
        }

        Assert.Equal(SmallPhotoCount + 1, photos);
        Assert.Contains(oversizedPersonId.ToString(), photoIds);

        var database = new LocalDatabase(connectionString);
        var store = new MemoryStore();
        var failingApi = new ScriptedPhotoApi
        {
            Result = new ClinicHttpResult<PersonPhotoSyncResponse>(false, 500, null, "interrupted"),
        };
        var registration = new TenantRegistration(
            CustomerId.ToString("D"),
            "photo-test",
            true,
            Path.GetTempPath(),
            "localhost",
            DatabaseName,
            "test",
            "https://localhost");
        var orchestrator = new PersonPhotoSyncOrchestrator(
            new SqlPersonPhotoReader(database),
            store,
            failingApi,
            NullLogger<PersonPhotoSyncOrchestrator>.Instance);

        await orchestrator.StartAsync(registration, CustomerId, CancellationToken.None);

        Assert.Equal(1, failingApi.Calls);
        Assert.Null(store.State.LastPersonId);
        Assert.Empty(store.State.UnresolvedPhotos);
        Assert.Equal(PhotoSyncStatus.Failed, store.State.Status);

        failingApi.SentIds.Clear();
        failingApi.Result = new ClinicHttpResult<PersonPhotoSyncResponse>(
            true,
            200,
            new PersonPhotoSyncResponse { AppliedCount = 1 },
            null);
        await orchestrator.StartAsync(registration, CustomerId, CancellationToken.None);

        Assert.Equal(PhotoSyncStatus.Incomplete, store.State.Status);
        Assert.Contains(oversizedPersonId.ToString(), store.State.UnresolvedPersonIds);
        Assert.Equal(SmallPhotoCount, failingApi.SentIds.Distinct().Count());
        Assert.DoesNotContain(oversizedPersonId.ToString(), failingApi.SentIds);
    }

    private static async Task<string> CreateDatabaseAsync()
    {
        await using var master = new SqlConnection(MasterConnectionString());
        await master.OpenAsync();
        await ExecuteAsync(master, $"""
            IF DB_ID(N'{DatabaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{DatabaseName}];
            END
            CREATE DATABASE [{DatabaseName}];
            """);
        return ConnectionString();
    }

    private static async Task CreatePersonTableAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await ExecuteAsync(connection, """
            CREATE TABLE dbo.TB_Person
            (
                Person_ID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                SourceID NVARCHAR(36) NULL,
                Gender NVARCHAR(64) NULL,
                BloodType NVARCHAR(64) NULL,
                Title NVARCHAR(64) NULL,
                First_Name NVARCHAR(75) NULL,
                Father_Name NVARCHAR(75) NULL,
                Last_Name NVARCHAR(75) NULL,
                Birth_Date DATETIME NULL,
                Street NVARCHAR(450) NULL,
                Zip NVARCHAR(50) NULL,
                Mobile NVARCHAR(50) NULL,
                E_mail NVARCHAR(150) NULL,
                Active BIT NULL,
                Photo VARBINARY(MAX) NULL,
                Date_Created DATETIME NOT NULL,
                Date_Modified DATETIME NOT NULL
            );
            """);
    }

    private static async Task DeployProceduresAsync(string connectionString)
    {
        string sqlDirectory = ShippedSqlDirectory();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        foreach (string fileName in new[] { "51_SP_FirstSyncPersons.sql", "59_SP_FirstSyncPersonPhotos.sql" })
        {
            string script = await File.ReadAllTextAsync(Path.Combine(sqlDirectory, fileName));
            foreach (string batch in SplitBatches(script))
                await ExecuteAsync(connection, batch);
        }
    }

    private static async Task<int> SeedPersonsAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await ExecuteAsync(connection, $"""
            ;WITH n AS
            (
                SELECT TOP ({PersonCount}) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
                FROM sys.all_objects AS a
                CROSS JOIN sys.all_objects AS b
            )
            INSERT INTO dbo.TB_Person
            (
                First_Name, Active, Photo, Date_Created, Date_Modified
            )
            SELECT
                CONCAT(N'P', n.n),
                1,
                CASE WHEN n.n <= {SmallPhotoCount} THEN 0x010203 ELSE NULL END,
                SYSUTCDATETIME(),
                SYSUTCDATETIME()
            FROM n
            ORDER BY n.n;
            """);

        byte[] oversized = new byte[PersonPhotoBatchPlanner.MaxSinglePhotoBytes + 1];
        oversized[0] = 9;
        await using var update = new SqlCommand(
            """
            UPDATE dbo.TB_Person
            SET Photo = @Photo
            OUTPUT INSERTED.Person_ID
            WHERE First_Name = @Name;
            """,
            connection);
        update.Parameters.Add("@Photo", System.Data.SqlDbType.VarBinary, -1).Value = oversized;
        update.Parameters.Add("@Name", System.Data.SqlDbType.NVarChar, 75).Value = $"P{SmallPhotoCount + 1}";
        object? id = await update.ExecuteScalarAsync();
        return Convert.ToInt32(id);
    }

    private static async Task<PersonPage> ReadPersonPageAsync(string connectionString, string? afterKey, int limit)
    {
        var stopwatch = Stopwatch.StartNew();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("dbo.SP_FirstSyncPersons", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure,
            CommandTimeout = 30,
        };
        command.Parameters.Add("@AfterKey", System.Data.SqlDbType.NVarChar, 150).Value =
            string.IsNullOrWhiteSpace(afterKey) ? DBNull.Value : afterKey;
        command.Parameters.Add("@Limit", System.Data.SqlDbType.Int).Value = limit;

        var rows = new List<PersonRow>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add(new PersonRow(
                reader.GetString(reader.GetOrdinal("core_id")),
                reader.IsDBNull(reader.GetOrdinal("mobile_id")) ? null : reader.GetString(reader.GetOrdinal("mobile_id")),
                reader.IsDBNull(reader.GetOrdinal("profile_photo"))));
        }

        stopwatch.Stop();
        return new PersonPage(rows, stopwatch.ElapsedMilliseconds);
    }

    private static async Task<List<string>> ReadPhotoPageAsync(string connectionString, string? afterKey, int limit)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("dbo.SP_FirstSyncPersonPhotos", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure,
            CommandTimeout = 120,
        };
        command.Parameters.Add("@AfterKey", System.Data.SqlDbType.NVarChar, 150).Value =
            string.IsNullOrWhiteSpace(afterKey) ? DBNull.Value : afterKey;
        command.Parameters.Add("@Limit", System.Data.SqlDbType.Int).Value = limit;
        var ids = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        int idOrdinal = reader.GetOrdinal("core_id");
        int photoOrdinal = reader.GetOrdinal("photo");
        while (await reader.ReadAsync())
        {
            Assert.Equal(typeof(byte[]), reader.GetFieldType(photoOrdinal));
            ids.Add(reader.GetString(idOrdinal));
        }

        return ids;
    }

    private static async Task ExecuteAsync(SqlConnection connection, string sql)
    {
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 120 };
        await command.ExecuteNonQueryAsync();
    }

    private static IEnumerable<string> SplitBatches(string script) =>
        Regex.Split(script, @"^\s*GO\s*(?:--.*)?$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
            .Select(batch => batch.Trim())
            .Where(batch => batch.Length > 0);

    private static string MasterConnectionString() =>
        "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True";

    private static string ConnectionString() =>
        $"Server=localhost;Database={DatabaseName};Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True";

    private static string ShippedSqlDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var sql = Path.Combine(directory.FullName, "src", "Dentrooper360SyncService.Wizard", "sql");
            if (File.Exists(Path.Combine(sql, "procedures.txt")))
                return sql;

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("The shipped SQL procedure package was not found.");
    }

    private sealed record PersonRow(string CoreId, string? MobileId, bool PhotoIsNull);

    private sealed record PersonPage(List<PersonRow> Rows, long ElapsedMilliseconds);

    private sealed class LocalDatabase(string connectionString) : ICoreDatabase
    {
        public async Task<T> ExecuteAsync<T>(Func<SqlConnection, CancellationToken, Task<T>> command, CancellationToken cancellationToken)
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            return await command(connection, cancellationToken);
        }
    }

    private sealed class MemoryStore : IPhotoSyncStateStore
    {
        public PhotoSyncState State { get; private set; } = new();

        public PhotoSyncState Read(TenantRegistration registration) => State;

        public void Write(TenantRegistration registration, PhotoSyncState state) => State = state;
    }

    private sealed class ScriptedPhotoApi : IClinicApiClient
    {
        public ClinicHttpResult<PersonPhotoSyncResponse> Result { get; set; } =
            new(true, 200, new PersonPhotoSyncResponse(), null);

        public int Calls { get; private set; }

        public List<string> SentIds { get; } = [];

        public Task<ClinicHttpResult<PersonPhotoSyncResponse>> SyncPersonPhotosAsync(
            PersonPhotoSyncRequest request,
            CancellationToken cancellationToken)
        {
            Calls++;
            SentIds.AddRange(request.Photos.Select(photo => photo.CoreId!));
            return Task.FromResult(Result);
        }

        public Task<ClinicHttpResult<CorePullResponse>> PullAsync(CorePullRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CorePushResponse>> PushAsync(CorePushRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CoreFirstSyncResponse>> FirstSyncAsync(CoreFirstSyncRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CoreAckResponse>> AckAsync(CoreAckRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<VerifyCustomerResponse>> VerifyCustomerAsync(
            Guid customerId,
            string productId,
            CancellationToken cancellationToken,
            string? apiKey = null) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<RefreshResponse>> RefreshAsync(string refreshToken, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
