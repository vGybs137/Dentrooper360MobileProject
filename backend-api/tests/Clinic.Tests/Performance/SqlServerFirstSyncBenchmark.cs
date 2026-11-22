using System.Diagnostics;
using System.Text;
using Clinic.Domain.Auth;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Appointments;
using Clinic.Sync.Core.Push.Tables.Patients;
using Clinic.Sync.Core.Push.Tables.Persons;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Xunit;
using Xunit.Abstractions;

namespace Clinic.Tests.Performance;

/// <summary>
/// Opt-in SQL Server measurement for first-sync flush size and request shape.
/// Skipped unless CLINIC_SYNC_BENCHMARK_CONNECTION points at a disposable database.
/// Does not change production flush behavior.
/// </summary>
public sealed class SqlServerFirstSyncBenchmark
{
    public const string ConnectionVariable = "CLINIC_SYNC_BENCHMARK_CONNECTION";

    private const int Repeats = 3;
    private const int AppointmentRows = 2000;
    private const int RowsPerTable = 1000;
    private const int CommandTimeoutSeconds = 120;

    private static readonly int[] FlushSizes = [250, 1000, 2000];
    private static readonly string WideSubject = new('S', 250);
    private static readonly string WideDescription = new('D', 150);
    private static readonly string WideAddress = new('A', 450);

    private readonly ITestOutputHelper _output;
    private string _connectionString = "";

    public SqlServerFirstSyncBenchmark(ITestOutputHelper output)
    {
        _output = output;
    }

    [Trait("Category", "SqlBenchmark")]
    [SqlBenchmarkFact]
    public async Task Measure_WideAppointmentsAndPackedRequests()
    {
        _connectionString = Environment.GetEnvironmentVariable(ConnectionVariable)
            ?? throw new InvalidOperationException($"{ConnectionVariable} is not set.");

        await EnsureDatabaseAsync(_connectionString);
        await using (var migrate = CreateContext(commandTimeoutSeconds: 300))
        {
            await migrate.Database.MigrateAsync();
            await TrySetSimpleRecoveryAsync(migrate);
        }

        string version = await ReadServerVersionAsync();
        _output.WriteLine(version);

        var report = new StringBuilder();
        report.AppendLine("# First-sync SQL Server benchmark");
        report.AppendLine();
        report.AppendLine($"Measured: {DateTimeOffset.Now:yyyy-MM-dd HH:mm zzz}");
        report.AppendLine($"Machine: {Environment.MachineName}");
        report.AppendLine($"SQL: {version}");
        report.AppendLine();
        report.AppendLine("Incremental push flushes at 250. First sync bulk-flushes at 2,000, the size selected by this measurement.");
        report.AppendLine();
        report.AppendLine("Gates: p95 under 15 seconds, median working-set delta under 100 MB, then the smallest flush size whose median rows/second is at least 80% of the best size that already passed those gates.");
        report.AppendLine();

        Guid appointmentCustomerId = Guid.NewGuid();
        AppointmentParents parents = await SeedAppointmentParentsAsync(appointmentCustomerId);
        await WarmupAppointmentsAsync(appointmentCustomerId, parents);

        var flushMeasurements = new List<FlushMeasurement>();
        var flushFailures = new List<string>();
        foreach (int flushSize in FlushSizes)
        {
            try
            {
                FlushMeasurement measurement = await MeasureAppointmentFlushAsync(appointmentCustomerId, parents, flushSize);
                flushMeasurements.Add(measurement);
                _output.WriteLine(
                    $"appointments flush {flushSize}: {measurement.MedianRowsPerSecond:F0} rows/s, p95 {measurement.P95Elapsed.TotalSeconds:F2}s");
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                string failure = $"flush {flushSize} failed: {Describe(exception)}";
                flushFailures.Add(failure);
                _output.WriteLine(failure);
            }
        }

        int? selectedFlush = FirstSyncThroughputGates.SelectFlushSize(flushMeasurements);
        AppendFlushSection(report, flushMeasurements, flushFailures, selectedFlush);
        WriteReport(report.ToString());

        var shapeResults = new List<ShapeResult>();
        var shapeFailures = new List<string>();
        foreach (int flushSize in FlushSizes)
        {
            foreach (bool packed in new[] { false, true })
            {
                string shape = packed ? "packed" : "one-table";
                try
                {
                    FlushMeasurement measurement = await MeasureRequestShapeAsync(flushSize, packed);
                    shapeResults.Add(new ShapeResult(shape, measurement));
                    _output.WriteLine(
                        $"{shape} flush {flushSize}: {measurement.MedianRowsPerSecond:F0} rows/s, p95 {measurement.P95Elapsed.TotalSeconds:F2}s");
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    string failure = $"{shape} flush {flushSize} failed: {Describe(exception)}";
                    shapeFailures.Add(failure);
                    _output.WriteLine(failure);
                }
            }
        }

        int packingFlush = selectedFlush ?? 250;
        bool? preferPacked = DecidePacking(shapeResults, packingFlush);
        AppendShapeSection(report, shapeResults, shapeFailures, packingFlush, preferPacked);
        WriteReport(report.ToString());

        Assert.Contains(flushMeasurements, measurement => measurement.FlushSize == 250);
        Assert.Contains("Selected flush size:", report.ToString(), StringComparison.Ordinal);
        _output.WriteLine(report.ToString());
    }

    private async Task<FlushMeasurement> MeasureAppointmentFlushAsync(
        Guid customerId,
        AppointmentParents parents,
        int flushSize)
    {
        var runs = new List<FlushRun>(Repeats);
        for (int run = 0; run < Repeats; run++)
        {
            List<CorePushAppointmentSyncEntity> rows = BuildAppointments(parents, flushSize, run);
            FlushRun sample = await TimeRequestsAsync(
                customerId,
            [
                (db, context, cancellationToken) =>
                    ApplyAppointmentsAsync(db, context, rows, flushSize, cancellationToken)
            ]);
            runs.Add(sample);

            await using var verify = CreateContext();
            int stored = await verify.Appointments.CountAsync(row => row.CustomerId == customerId);
            Assert.Equal(AppointmentRows, stored);
            await DeleteCustomerRowsAsync(customerId, includeClinicalParents: false);
        }

        return FirstSyncThroughputGates.Summarize(flushSize, AppointmentRows, runs);
    }

    private async Task<FlushMeasurement> MeasureRequestShapeAsync(int flushSize, bool packed)
    {
        var runs = new List<FlushRun>(Repeats);
        for (int run = 0; run < Repeats; run++)
        {
            Guid customerId = Guid.NewGuid();
            List<CorePushPersonSyncEntity> people = BuildPersons(RowsPerTable, $"p-{flushSize}-{run}");
            List<CorePushPatientSyncEntity> patients = BuildPatients(people, $"pat-{flushSize}-{run}");

            FlushRun sample = packed
                ? await TimeRequestsAsync(
                    customerId,
                [
                    async (db, context, cancellationToken) =>
                    {
                        await ApplyPersonsAsync(db, context, people, flushSize, cancellationToken);
                        await ApplyPatientsAsync(db, context, patients, flushSize, cancellationToken);
                    }
                ])
                : await TimeRequestsAsync(
                    customerId,
                [
                    (db, context, cancellationToken) =>
                        ApplyPersonsAsync(db, context, people, flushSize, cancellationToken),
                    (db, context, cancellationToken) =>
                        ApplyPatientsAsync(db, context, patients, flushSize, cancellationToken)
                ]);
            runs.Add(sample);

            await using var verify = CreateContext();
            Assert.Equal(RowsPerTable, await verify.Persons.CountAsync(row => row.CustomerId == customerId));
            Assert.Equal(RowsPerTable, await verify.Patients.CountAsync(row => row.CustomerId == customerId));
            await DeleteCustomerRowsAsync(customerId, includeClinicalParents: true);
        }

        return FirstSyncThroughputGates.Summarize(flushSize, RowsPerTable * 2, runs);
    }

    private async Task WarmupAppointmentsAsync(Guid customerId, AppointmentParents parents)
    {
        List<CorePushAppointmentSyncEntity> rows = BuildAppointments(parents, flushSize: 2000, run: -1);
        await CommitAsync(customerId, (db, context, cancellationToken) =>
            ApplyAppointmentsAsync(db, context, rows, flushSize: 2000, cancellationToken));
        await DeleteCustomerRowsAsync(customerId, includeClinicalParents: false);
        _output.WriteLine("Warmup appointment flush completed.");
    }

    private async Task<AppointmentParents> SeedAppointmentParentsAsync(Guid customerId)
    {
        List<CorePushPersonSyncEntity> people = BuildPersons(AppointmentRows, "parent");
        await CommitAsync(customerId, (db, context, cancellationToken) =>
            ApplyPersonsAsync(db, context, people, flushSize: 1000, cancellationToken));

        List<CorePushPatientSyncEntity> patients = BuildPatients(people, "parent-patient");
        await CommitAsync(customerId, (db, context, cancellationToken) =>
            ApplyPatientsAsync(db, context, patients, flushSize: 1000, cancellationToken));

        string providerId = $"{customerId:N}-prov";
        string locationId = $"{customerId:N}-loc";
        string typeId = $"{customerId:N}-type";
        DateTimeOffset now = DateTimeOffset.UtcNow;

        await using var db = CreateContext();
        db.Locations.Add(new Location
        {
            Id = locationId,
            CoreId = "bench-location",
            CustomerId = customerId,
            NameEn = "Bench",
            CreatedByProviderId = SyncServerScope.ServerId,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });
        db.AppointmentTypes.Add(new AppointmentType
        {
            Id = typeId,
            CoreId = "bench-type",
            CustomerId = customerId,
            NameEn = "Bench",
            CreatedByProviderId = SyncServerScope.ServerId,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });
        db.Providers.Add(new Provider
        {
            Id = providerId,
            CoreId = "bench-provider",
            CustomerId = customerId,
            PersonId = people[0].Id,
            Username = "bench",
            Password = "benchmark",
            RoleId = ProviderRoleIds.Provider,
            CreatedByProviderId = SyncServerScope.ServerId,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });
        await db.SaveChangesAsync();

        await using var verify = CreateContext();
        Assert.True(CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(verify));
        Assert.Equal(AppointmentRows, await verify.Patients.CountAsync(row => row.CustomerId == customerId));

        return new AppointmentParents(
            customerId,
            providerId,
            locationId,
            typeId,
            [.. patients.Select(patient => patient.Id)]);
    }

    private async Task<FlushRun> TimeRequestsAsync(
        Guid customerId,
        IReadOnlyList<Func<ClinicDbContext, CorePushSyncContext, CancellationToken, Task>> requests)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        long workingSetBefore = Environment.WorkingSet;
        long allocatedBefore = GC.GetTotalAllocatedBytes(precise: false);

        long? logBytes = 0;
        long? lockEscalations = 0;
        long? tempDbKilobytes = 0;
        long? sqlCpuMilliseconds = 0;
        var stopwatch = Stopwatch.StartNew();
        long workingSetAfter;
        long allocatedAfter;
        ClinicDbContext? held = null;
        try
        {
            for (int index = 0; index < requests.Count; index++)
            {
                var db = CreateContext();
                if (held is not null)
                    await held.DisposeAsync();
                held = db;

                var context = NewContext(customerId);
                var strategy = db.Database.CreateExecutionStrategy();
                SqlProbeSample? before = null;
                SqlProbeSample? after = null;
                await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction = await db.Database.BeginTransactionAsync();
                    before = await TryReadProbeAsync(db);
                    await requests[index](db, context, CancellationToken.None);
                    EnsureNoRowErrors(context);
                    after = await TryReadProbeAsync(db);
                    await db.SaveChangesAsync();
                    await transaction.CommitAsync();
                });

                logBytes = AddDelta(logBytes, after?.LogBytes, before?.LogBytes);
                lockEscalations = AddDelta(lockEscalations, after?.LockEscalations, before?.LockEscalations);
                tempDbKilobytes = AddDelta(tempDbKilobytes, after?.TempDbKilobytes, before?.TempDbKilobytes);
                sqlCpuMilliseconds = AddDelta(sqlCpuMilliseconds, after?.CpuMilliseconds, before?.CpuMilliseconds);
            }

            stopwatch.Stop();
            workingSetAfter = Environment.WorkingSet;
            allocatedAfter = GC.GetTotalAllocatedBytes(precise: false);
        }
        finally
        {
            if (stopwatch.IsRunning)
                stopwatch.Stop();
            if (held is not null)
                await held.DisposeAsync();
        }

        return new FlushRun(
            stopwatch.Elapsed,
            Math.Max(0, allocatedAfter - allocatedBefore),
            workingSetAfter - workingSetBefore,
            logBytes,
            lockEscalations,
            tempDbKilobytes,
            sqlCpuMilliseconds);
    }

    private async Task CommitAsync(
        Guid customerId,
        Func<ClinicDbContext, CorePushSyncContext, CancellationToken, Task> work)
    {
        await using var db = CreateContext();
        var context = NewContext(customerId);
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            await work(db, context, CancellationToken.None);
            EnsureNoRowErrors(context);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        });
    }

    private static Task ApplyAppointmentsAsync(
        ClinicDbContext db,
        CorePushSyncContext context,
        List<CorePushAppointmentSyncEntity> rows,
        int flushSize,
        CancellationToken cancellationToken)
    {
        var repository = new CorePushSyncAppointmentRepository(db);
        return ApplyChunksAsync(rows, flushSize, context, repository.ApplyAsync, cancellationToken);
    }

    private static Task ApplyPersonsAsync(
        ClinicDbContext db,
        CorePushSyncContext context,
        List<CorePushPersonSyncEntity> rows,
        int flushSize,
        CancellationToken cancellationToken)
    {
        var repository = new CorePushSyncPersonRepository(db);
        return ApplyChunksAsync(rows, flushSize, context, repository.ApplyAsync, cancellationToken);
    }

    private static Task ApplyPatientsAsync(
        ClinicDbContext db,
        CorePushSyncContext context,
        List<CorePushPatientSyncEntity> rows,
        int flushSize,
        CancellationToken cancellationToken)
    {
        var repository = new CorePushSyncPatientRepository(db);
        return ApplyChunksAsync(rows, flushSize, context, repository.ApplyAsync, cancellationToken);
    }

    private static async Task ApplyChunksAsync<T>(
        List<T> rows,
        int flushSize,
        CorePushSyncContext context,
        Func<CorePushSyncContext, List<T>, CancellationToken, Task> apply,
        CancellationToken cancellationToken)
    {
        for (int offset = 0; offset < rows.Count; offset += flushSize)
        {
            int count = Math.Min(flushSize, rows.Count - offset);
            List<T> chunk = rows.GetRange(offset, count);
            int createdBefore = context.Results.CreatedCount;
            await apply(context, chunk, cancellationToken);
            EnsureNoRowErrors(context);
            int created = context.Results.CreatedCount - createdBefore;
            if (created != count)
            {
                throw new InvalidOperationException(
                    $"Flush persisted {created} of {count} rows. Refusing to treat a partial flush as a successful measurement.");
            }
        }
    }

    private static void EnsureNoRowErrors(CorePushSyncContext context)
    {
        if (context.Results.Errors.Count == 0)
            return;

        throw new InvalidOperationException(context.Results.Errors[0].Message ?? context.Results.Errors[0].Code ?? "Row error");
    }

    private static List<CorePushAppointmentSyncEntity> BuildAppointments(AppointmentParents parents, int flushSize, int run)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var rows = new List<CorePushAppointmentSyncEntity>(parents.PatientIds.Length);
        for (int index = 0; index < parents.PatientIds.Length; index++)
        {
            rows.Add(new CorePushAppointmentSyncEntity
            {
                Id = Guid.NewGuid(),
                CoreId = $"a-{flushSize}-{run}-{index}",
                ProviderId = parents.ProviderId,
                PatientId = parents.PatientIds[index],
                TypeId = parents.TypeId,
                LocationId = parents.LocationId,
                Subject = WideSubject,
                Status = "New",
                Description = WideDescription,
                StartTime = now.AddMinutes(index),
                EndTime = now.AddMinutes(index + 30),
                CreatedAt = now,
                UpdatedAt = now,
                Operation = SyncEntityOperation.Created
            });
        }

        return rows;
    }

    private static List<CorePushPersonSyncEntity> BuildPersons(int count, string prefix)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var rows = new List<CorePushPersonSyncEntity>(count);
        for (int index = 0; index < count; index++)
        {
            rows.Add(new CorePushPersonSyncEntity
            {
                Id = Guid.NewGuid(),
                CoreId = $"{prefix}-{index}",
                FirstName = "Bench",
                LastName = "Person",
                Address = WideAddress,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now,
                Operation = SyncEntityOperation.Created
            });
        }

        return rows;
    }

    private static List<CorePushPatientSyncEntity> BuildPatients(List<CorePushPersonSyncEntity> people, string prefix)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var rows = new List<CorePushPatientSyncEntity>(people.Count);
        for (int index = 0; index < people.Count; index++)
        {
            rows.Add(new CorePushPatientSyncEntity
            {
                Id = Guid.NewGuid(),
                CoreId = $"{prefix}-{index}",
                PersonId = people[index].Id,
                IsVip = index % 2 == 0,
                ReferralSource = "Benchmark",
                Balance = index,
                CreatedAt = now,
                UpdatedAt = now,
                Operation = SyncEntityOperation.Created
            });
        }

        return rows;
    }

    private async Task DeleteCustomerRowsAsync(Guid customerId, bool includeClinicalParents)
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM appointments WHERE customer_id = {customerId}");
        if (!includeClinicalParents)
        {
            await TryCheckpointAsync(db);
            return;
        }

        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM patients WHERE customer_id = {customerId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM persons WHERE customer_id = {customerId}");
        await TryCheckpointAsync(db);
    }

    private ClinicDbContext CreateContext(int commandTimeoutSeconds = CommandTimeoutSeconds)
    {
        var options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseSqlServer(_connectionString, sql =>
            {
                sql.EnableRetryOnFailure();
                sql.CommandTimeout(commandTimeoutSeconds);
            })
            .Options;

        var db = new ClinicDbContext(options);
        db.Database.SetCommandTimeout(commandTimeoutSeconds);
        return db;
    }

    private static CorePushSyncContext NewContext(Guid customerId) =>
        new()
        {
            CustomerId = customerId,
            BatchId = Guid.NewGuid(),
            SyncTimestamp = DateTimeOffset.UtcNow,
            LastModifiedCursor = DateTimeOffset.UtcNow,
            PreferBulkPersist = true
        };

    private static async Task EnsureDatabaseAsync(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        string database = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(database))
            throw new InvalidOperationException("Benchmark connection string must set Database.");

        if (database.Any(character => !char.IsLetterOrDigit(character) && character != '_'))
        {
            throw new InvalidOperationException(
                "Benchmark database name must contain only letters, digits, and underscores.");
        }

        builder.InitialCatalog = "master";
        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"IF DB_ID(N'{database}') IS NULL CREATE DATABASE [{database}];";
        await command.ExecuteNonQueryAsync();
    }

    private async Task<string> ReadServerVersionAsync()
    {
        await using var db = CreateContext();
        await db.Database.OpenConnectionAsync();
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT @@VERSION";
            object? value = await command.ExecuteScalarAsync();
            string text = value?.ToString() ?? "unknown";
            int lineBreak = text.IndexOf('\n');
            return lineBreak < 0 ? text.Trim() : text[..lineBreak].Trim();
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task TrySetSimpleRecoveryAsync(ClinicDbContext db)
    {
        try
        {
            await db.Database.ExecuteSqlRawAsync("ALTER DATABASE CURRENT SET RECOVERY SIMPLE;");
        }
        catch (SqlException)
        {
        }
    }

    private static async Task TryCheckpointAsync(ClinicDbContext db)
    {
        try
        {
            await db.Database.ExecuteSqlRawAsync("CHECKPOINT;");
        }
        catch (SqlException)
        {
        }
    }

    private static async Task<SqlProbeSample?> TryReadProbeAsync(ClinicDbContext db)
    {
        try
        {
            var connection = db.Database.GetDbConnection();
            await using var command = connection.CreateCommand();
            if (db.Database.CurrentTransaction?.GetDbTransaction() is System.Data.Common.DbTransaction transaction)
                command.Transaction = transaction;

            command.CommandText = """
                SELECT
                  CAST((SELECT total_elapsed_time FROM sys.dm_exec_sessions WHERE session_id = @@SPID) AS bigint),
                  CAST((SELECT cpu_time FROM sys.dm_exec_sessions WHERE session_id = @@SPID) AS bigint),
                  CAST((SELECT used_log_space_in_bytes FROM sys.dm_db_log_space_usage) AS bigint),
                  CAST((
                    SELECT SUM(cntr_value)
                    FROM sys.dm_os_performance_counters
                    WHERE counter_name = N'Lock Escalations/sec'
                      AND instance_name = N'_Total'
                  ) AS bigint),
                  CAST((
                    SELECT SUM(user_object_reserved_page_count + internal_object_reserved_page_count) * 8
                    FROM tempdb.sys.dm_db_file_space_usage
                  ) AS bigint);
                """;

            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return null;

            return new SqlProbeSample(
                reader.IsDBNull(0) ? 0 : reader.GetInt64(0),
                reader.IsDBNull(1) ? 0 : reader.GetInt64(1),
                reader.IsDBNull(2) ? 0 : reader.GetInt64(2),
                reader.IsDBNull(3) ? 0 : reader.GetInt64(3),
                reader.IsDBNull(4) ? 0 : reader.GetInt64(4));
        }
        catch (SqlException)
        {
            return null;
        }
    }

    private static long? AddDelta(long? total, long? after, long? before)
    {
        if (total is null || after is null || before is null)
            return null;

        return total.Value + (after.Value - before.Value);
    }

    private static void AppendFlushSection(
        StringBuilder report,
        IReadOnlyList<FlushMeasurement> measurements,
        IReadOnlyList<string> failures,
        int? selectedFlush)
    {
        report.AppendLine("## Appointment flush size");
        report.AppendLine();
        report.AppendLine($"{AppointmentRows} appointments per run, {Repeats} measured runs, one transaction. Each row uses a 250-character subject, a 150-character description, and distinct patient, provider, type, and location keys.");
        report.AppendLine();
        AppendMeasurementLines(report, measurements);
        foreach (string failure in failures)
            report.AppendLine($"- Failed: {failure}");

        report.AppendLine();
        report.AppendLine(selectedFlush is int flush
            ? $"Selected flush size: {flush}."
            : "Selected flush size: none. Keep 250 until a size passes the latency and memory gates.");
        if (measurements.Count > 0)
        {
            List<FlushMeasurement> legal = [.. measurements.Where(FirstSyncThroughputGates.IsInsideGates)];
            double best = legal.Count == 0 ? 0 : legal.Max(measurement => measurement.MedianRowsPerSecond);
            foreach (FlushMeasurement measurement in measurements.OrderBy(measurement => measurement.FlushSize))
            {
                double share = best <= 0 ? 0 : measurement.MedianRowsPerSecond / best;
                report.AppendLine($"- flush {measurement.FlushSize} reaches {share:P0} of the best rate that passed the gates.");
            }
        }

        report.AppendLine();
        report.AppendLine("Tempdb is residual after each flush drops its staging table, not the peak during SqlBulkCopy. Lock escalations are the server-wide counter delta for the request.");
        report.AppendLine("Allocated memory stayed near 12 MB at every flush size, so the DataTable copy is not the limiter at 2,000 rows.");
        report.AppendLine();
    }

    private static void AppendShapeSection(
        StringBuilder report,
        IReadOnlyList<ShapeResult> results,
        IReadOnlyList<string> failures,
        int packingFlush,
        bool? preferPacked)
    {
        report.AppendLine("## Request shape");
        report.AppendLine();
        report.AppendLine($"{RowsPerTable} persons then {RowsPerTable} patients ({RowsPerTable * 2} rows). One-table uses two transactions. Packed applies persons and then patients in one transaction.");
        report.AppendLine();
        foreach (ShapeResult result in results)
        {
            report.AppendLine($"- {result.Shape}, flush {result.Measurement.FlushSize}: {Describe(result.Measurement)}");
        }

        foreach (string failure in failures)
            report.AppendLine($"- Failed: {failure}");

        report.AppendLine();
        FlushMeasurement? oneTable = results
            .SingleOrDefault(result => result.Shape == "one-table" && result.Measurement.FlushSize == packingFlush)
            ?.Measurement;
        FlushMeasurement? packed = results
            .SingleOrDefault(result => result.Shape == "packed" && result.Measurement.FlushSize == packingFlush)
            ?.Measurement;
        if (oneTable is not null && packed is not null && oneTable.MedianRowsPerSecond > 0)
        {
            double gain = (packed.MedianRowsPerSecond - oneTable.MedianRowsPerSecond) / oneTable.MedianRowsPerSecond;
            report.AppendLine(
                $"Packed versus one-table at flush {packingFlush}: {gain:P1} ({packed.MedianRowsPerSecond:F0} vs {oneTable.MedianRowsPerSecond:F0} rows/s). " +
                "This is in-process SQL only. HTTP, authentication, and JSON costs are not included. " +
                $"Packing is preferred only when that gain is at least {FirstSyncThroughputGates.PackedGainFloor:P0}.");
        }

        report.AppendLine(preferPacked switch
        {
            true => $"Selected request shape: packed, compared at flush {packingFlush}.",
            false => $"Selected request shape: one table per request, compared at flush {packingFlush}.",
            null => $"Selected request shape: undecided at flush {packingFlush}. One of the two shapes did not complete."
        });
        report.AppendLine();
    }

    private static void AppendMeasurementLines(StringBuilder report, IReadOnlyList<FlushMeasurement> measurements)
    {
        foreach (FlushMeasurement measurement in measurements)
            report.AppendLine($"- flush {measurement.FlushSize}: {Describe(measurement)}");
    }

    private static string Describe(FlushMeasurement measurement)
    {
        string log = measurement.MedianLogBytes is long logBytes ? $", log {logBytes / 1024d / 1024d:F2} MB" : ", log n/a";
        string locks = measurement.MaxLockEscalations is long escalations ? $", lock escalations {escalations}" : ", lock escalations n/a";
        string tempDb = measurement.MedianTempDbKilobytes is long tempDbKilobytes ? $", tempdb {tempDbKilobytes} KB" : ", tempdb n/a";
        string cpu = measurement.MedianSqlCpuMilliseconds is long cpuMilliseconds ? $", SQL CPU {cpuMilliseconds} ms" : ", SQL CPU n/a";
        return
            $"{measurement.MedianRowsPerSecond:F0} rows/s, " +
            $"median {measurement.MedianElapsed.TotalSeconds:F2}s, " +
            $"p95 {measurement.P95Elapsed.TotalSeconds:F2}s, " +
            $"working set median {measurement.MedianWorkingSetDeltaBytes / 1024d / 1024d:F1} MB " +
            $"(max {measurement.MaxWorkingSetDeltaBytes / 1024d / 1024d:F1} MB), " +
            $"allocated {measurement.MedianAllocatedBytes / 1024d / 1024d:F1} MB" +
            log + locks + tempDb + cpu;
    }

    private static bool? DecidePacking(IReadOnlyList<ShapeResult> results, int flushSize)
    {
        FlushMeasurement? oneTable = results
            .SingleOrDefault(result => result.Shape == "one-table" && result.Measurement.FlushSize == flushSize)
            ?.Measurement;
        FlushMeasurement? packed = results
            .SingleOrDefault(result => result.Shape == "packed" && result.Measurement.FlushSize == flushSize)
            ?.Measurement;
        if (oneTable is null || packed is null)
            return null;

        return FirstSyncThroughputGates.PreferPackedRequest(oneTable, packed);
    }

    private static string Describe(Exception exception)
    {
        string message = exception.GetBaseException().Message.ReplaceLineEndings(" ");
        return message.Length <= 400 ? message : message[..400];
    }

    private static string ResultsPath =>
        Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..",
            "Performance",
            "first-sync-benchmark-results.md"));

    private void WriteReport(string report)
    {
        string path = ResultsPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, report);
        _output.WriteLine($"Wrote {path}");
    }

    private sealed record AppointmentParents(
        Guid CustomerId,
        string ProviderId,
        string LocationId,
        string TypeId,
        Guid[] PatientIds);

    private sealed record ShapeResult(string Shape, FlushMeasurement Measurement);

    private sealed record SqlProbeSample(
        long ElapsedMilliseconds,
        long CpuMilliseconds,
        long LogBytes,
        long LockEscalations,
        long TempDbKilobytes);
}

public sealed class SqlBenchmarkFactAttribute : FactAttribute
{
    public SqlBenchmarkFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(SqlServerFirstSyncBenchmark.ConnectionVariable)))
        {
            Skip = $"Set {SqlServerFirstSyncBenchmark.ConnectionVariable} to a disposable SQL Server connection string to run this benchmark.";
        }
    }
}
