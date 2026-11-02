using System.Reflection;
using System.Text.Json;
using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Sync;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Tenant;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public class ClinicPullSyncEngineTests
{
    private static readonly Guid CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
    private static readonly Guid BatchId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Fact]
    public async Task Pull_with_one_created_patient_applies_and_acks_core_id()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = Pull(BatchId, created: [Patient("mobile-1")]),
        };
        var applicator = new RecordingApplicator();
        var engine = CreateEngine(Configured(directory.Path), api, applicator);
        var tenant = TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun();

        var result = await engine.RunAsync(tenant, CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(1, result.CreatedCount);
        Assert.Equal(0, result.FailedCount);
        var apply = Assert.Single(applicator.Calls);
        Assert.Equal("patients", apply.Table);
        Assert.Equal("created", apply.Operation);
        Assert.Equal("mobile-1", apply.MobileId);
        Assert.NotNull(api.LastAck);
        var ackCreated = Assert.Single(api.LastAck!.Created!);
        Assert.Equal("patients", ackCreated.Table);
        Assert.Equal("mobile-1", ackCreated.MobileId);
        Assert.Equal("481", ackCreated.CoreId);
    }

    [Fact]
    public async Task Pull_http_failure_does_not_apply_or_ack()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = new ClinicHttpResult<CorePullResponse>(false, 401, null, "Clinic API returned 401."),
        };
        var applicator = new RecordingApplicator();
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Contains("401", result.ErrorMessage, StringComparison.Ordinal);
        Assert.Empty(applicator.Calls);
        Assert.Equal(0, api.AckCount);
    }

    [Fact]
    public async Task Empty_batch_succeeds_without_ack()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = Pull(Guid.Empty),
        };
        var applicator = new RecordingApplicator();
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(0, result.CreatedCount);
        Assert.Empty(applicator.Calls);
        Assert.Equal(0, api.AckCount);
    }

    [Fact]
    public async Task Apply_row_failure_continues_and_acks_errors()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = Pull(BatchId, created: [Patient("mobile-1"), Patient("mobile-2")]),
        };
        var applicator = new RecordingApplicator
        {
            ResultFor = mobileId => mobileId == "mobile-1"
                ? new ApplySyncChangeResult(false, null, "CORE_REJECT", "row rejected")
                : new ApplySyncChangeResult(true, "482", null, null),
        };
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal("row rejected", result.ErrorMessage);
        Assert.Equal(1, result.CreatedCount);
        Assert.Equal(1, result.FailedCount);
        Assert.Equal(2, applicator.Calls.Count);
        Assert.Equal(1, api.AckCount);
        var ackError = Assert.Single(api.LastAck!.Errors!);
        Assert.Equal("mobile-1", ackError.MobileId);
        Assert.Equal("CORE_REJECT", ackError.Code);
        var ackCreated = Assert.Single(api.LastAck.Created!);
        Assert.Equal("482", ackCreated.CoreId);
    }

    [Fact]
    public async Task Missing_clinic_config_does_not_call_http()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi();
        var applicator = new RecordingApplicator();
        var engine = CreateEngine(new ClinicSettings(new ConfigurationBuilder().Build(), directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal("Clinic API is not configured.", result.ErrorMessage);
        Assert.Equal(0, api.PullCount);
        Assert.Equal(0, api.AckCount);
        Assert.Empty(applicator.Calls);
    }

    [Fact]
    public async Task Non_guid_customer_does_not_call_http()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi();
        var applicator = new RecordingApplicator();
        var engine = CreateEngine(Configured(directory.Path, clinicCustomerId: ""), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant("CUST", "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal("Clinic customer id is not a valid GUID.", result.ErrorMessage);
        Assert.Equal(0, api.PullCount);
        Assert.Empty(applicator.Calls);
    }

    [Fact]
    public async Task Cancellation_during_pull_is_not_a_tenant_failure()
    {
        using var directory = new TempConfigDirectory();
        using var cancellation = new CancellationTokenSource();
        var api = new FakeClinicApi { BlockPullUntilCancelled = true };
        var applicator = new RecordingApplicator();
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var run = engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            cancellation.Token);
        await api.PullStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(TimeSpan.FromSeconds(2)));
        Assert.Empty(applicator.Calls);
        Assert.Equal(0, api.AckCount);
    }

    [Fact]
    public async Task Person_batch_applies_once_and_acks_identity_core_id()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = PullPersons(BatchId, created: [Person("mobile-1", firstName: "Ada"), Person("mobile-2")]),
        };
        var applicator = new RecordingApplicator();
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(2, result.CreatedCount);
        Assert.Equal(0, result.FailedCount);
        Assert.Empty(applicator.Calls);
        Assert.Equal(CustomerId, Assert.Single(applicator.PersonCustomers));
        var batch = Assert.Single(applicator.PersonBatches);
        Assert.Equal(2, batch.Count);
        Assert.Equal(PersonSyncBatch.Create, batch[0].Operation);
        Assert.Equal("Ada", batch[0].FirstName);
        Assert.Null(batch[0].CoreId);
        Assert.Equal("mobile-2", batch[1].MobileId);
        Assert.NotNull(api.LastAck);
        Assert.Equal(2, api.LastAck!.Created!.Count);
        Assert.All(api.LastAck.Created, item => Assert.Equal("100", item.CoreId));
    }

    [Fact]
    public async Task Uppercase_person_result_is_acked_with_the_pull_mobile_id()
    {
        using var directory = new TempConfigDirectory();
        var mobileId = "a1b2c3d4-e5f6-7890-abcd-ef1234567890";
        var api = new FakeClinicApi
        {
            PullResult = PullPersons(BatchId, created: [Person(mobileId, firstName: "Ada")]),
        };
        var applicator = new RecordingApplicator
        {
            PersonResultFor = rows =>
            [
                new PersonSyncApplyResult(
                    rows[0].MobileId.ToUpperInvariant(),
                    "478",
                    rows[0].Operation,
                    true,
                    null,
                    null),
            ],
        };
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(1, result.CreatedCount);
        Assert.Equal(0, result.FailedCount);
        var created = Assert.Single(api.LastAck!.Created!);
        Assert.Equal(mobileId, created.MobileId);
        Assert.Equal("478", created.CoreId);
        Assert.Empty(api.LastAck.Errors!);
    }

    [Fact]
    public async Task Duplicate_person_row_is_removed_before_apply()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = PullPersons(BatchId, created: [Person("mobile-1"), Person("mobile-1", firstName: "Other")]),
        };
        var applicator = new RecordingApplicator();
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal(1, result.CreatedCount);
        Assert.Equal(1, result.FailedCount);
        var batch = Assert.Single(applicator.PersonBatches);
        var sent = Assert.Single(batch);
        Assert.Equal("mobile-1", sent.MobileId);
        Assert.Null(sent.FirstName);
        var error = Assert.Single(api.LastAck!.Errors!);
        Assert.Equal("DUPLICATE_ROW", error.Code);
        Assert.Equal("mobile-1", error.MobileId);
        Assert.Equal("100", Assert.Single(api.LastAck.Created!).CoreId);
    }

    [Fact]
    public async Task Person_update_not_found_is_acked_as_an_error()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = PullPersons(BatchId, updated: [Person("mobile-9", "55")]),
        };
        var applicator = new RecordingApplicator
        {
            PersonResultFor = rows =>
            [
                new PersonSyncApplyResult(
                    rows[0].MobileId,
                    rows[0].CoreId,
                    rows[0].Operation,
                    false,
                    "NOT_FOUND",
                    "Person was not found."),
            ],
        };
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal(0, result.UpdatedCount);
        Assert.Equal(0, result.CreatedCount);
        Assert.Equal(1, result.FailedCount);
        Assert.Equal(PersonSyncBatch.Update, Assert.Single(Assert.Single(applicator.PersonBatches)).Operation);
        Assert.Empty(api.LastAck!.Created!);
        var error = Assert.Single(api.LastAck.Errors!);
        Assert.Equal("NOT_FOUND", error.Code);
        Assert.Equal("55", error.CoreId);
        Assert.Equal("mobile-9", error.MobileId);
    }

    [Fact]
    public async Task Person_sql_exception_is_not_reported_as_success()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = PullPersons(BatchId, created: [Person("mobile-1"), Person("mobile-2")]),
        };
        var applicator = new RecordingApplicator
        {
            PersonException = CreateSqlException("Person sync procedure failed."),
        };
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal(0, result.CreatedCount);
        Assert.Equal(2, result.FailedCount);
        Assert.Empty(api.LastAck!.Created!);
        Assert.Equal(2, api.LastAck.Errors!.Count);
        Assert.All(api.LastAck.Errors, error =>
        {
            Assert.Equal("APPLY_FAILED", error.Code);
            Assert.Equal("Person sync procedure failed.", error.Message);
        });
    }

    [Fact]
    public async Task Persons_are_applied_before_patients_listed_first()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = PullPersonsThenPatients(patientsFirst: true),
        };
        var applicator = new RecordingApplicator();
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(["persons", "patients"], applicator.Order);
    }

    [Fact]
    public async Task Deferred_person_is_not_acknowledged()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = PullPersons(BatchId, updated: [Person("mobile-9", "55")]),
        };
        var applicator = new RecordingApplicator
        {
            PersonResultFor = rows =>
            [
                new PersonSyncApplyResult(rows[0].MobileId, rows[0].CoreId, rows[0].Operation, false, "MAPPING_NOT_FOUND", "Not mapped."),
            ],
        };
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(0, result.FailedCount);
        Assert.Empty(api.LastAck!.Created!);
        Assert.Empty(api.LastAck.Errors!);
    }

    [Fact]
    public async Task Patient_create_without_numeric_core_id_is_not_acknowledged_as_success()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = Pull(BatchId, created: [Patient("mobile-1")]),
        };
        var applicator = new RecordingApplicator
        {
            ResultFor = _ => new ApplySyncChangeResult(true, null, null, null),
        };
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal(0, result.CreatedCount);
        Assert.Empty(api.LastAck!.Created!);
        var error = Assert.Single(api.LastAck.Errors!);
        Assert.Equal("APPLY_FAILED", error.Code);
        Assert.Equal("mobile-1", error.MobileId);
        Assert.NotEqual("mobile-1", error.CoreId);
    }

    [Fact]
    public async Task Appointments_run_after_persons_and_patients()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi { PullResult = PullAppointmentsFirst() };
        var applicator = new RecordingApplicator();
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(["persons", "patients", "appointments"], applicator.Order);
    }

    [Fact]
    public async Task Appointment_create_acks_the_numeric_core_id_and_original_mobile_id()
    {
        using var directory = new TempConfigDirectory();
        var mobileId = "A1B2C3D4-E5F6-7890-ABCD-EF1234567890";
        var api = new FakeClinicApi
        {
            PullResult = PullAppointments(BatchId, created: [Appointment(mobileId)]),
        };
        var applicator = new RecordingApplicator
        {
            ResultFor = _ => new ApplySyncChangeResult(true, "900", null, null),
        };
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(1, result.CreatedCount);
        var call = Assert.Single(applicator.Calls);
        Assert.Equal("appointments", call.Table);
        Assert.Equal("created", call.Operation);
        Assert.Equal(mobileId, call.MobileId);
        var created = Assert.Single(api.LastAck!.Created!);
        Assert.Equal("appointments", created.Table);
        Assert.Equal(mobileId, created.MobileId);
        Assert.Equal("900", created.CoreId);
        Assert.Empty(api.LastAck.Errors!);
    }

    [Fact]
    public async Task Appointment_create_without_numeric_core_id_does_not_substitute_the_mobile_guid()
    {
        using var directory = new TempConfigDirectory();
        var mobileId = "a1b2c3d4-e5f6-7890-abcd-ef1234567890";
        var api = new FakeClinicApi
        {
            PullResult = PullAppointments(BatchId, created: [Appointment(mobileId)]),
        };
        var applicator = new RecordingApplicator
        {
            ResultFor = _ => new ApplySyncChangeResult(true, mobileId, null, null),
        };
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal(0, result.CreatedCount);
        Assert.Empty(api.LastAck!.Created!);
        var error = Assert.Single(api.LastAck.Errors!);
        Assert.Equal("APPLY_FAILED", error.Code);
        Assert.Equal(mobileId, error.MobileId);
        Assert.DoesNotContain(api.LastAck.Created ?? [], item => item.CoreId == mobileId);
    }

    [Fact]
    public async Task Appointment_update_and_delete_are_not_acknowledged_as_creates()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = PullAppointments(BatchId, updated: [Appointment("appt-u")], deleted: [Appointment("appt-d")]),
        };
        var applicator = new RecordingApplicator
        {
            ResultFor = _ => new ApplySyncChangeResult(true, "44", null, null),
        };
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(0, result.CreatedCount);
        Assert.Equal(1, result.UpdatedCount);
        Assert.Equal(1, result.DeletedCount);
        Assert.Empty(api.LastAck!.Created!);
        Assert.Empty(api.LastAck.Errors!);
        Assert.Equal(["updated", "deleted"], applicator.Calls.Select(call => call.Operation).ToArray());
    }

    [Fact]
    public async Task Appointment_missing_patient_is_deferred_and_not_acknowledged()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = PullAppointments(BatchId, created: [Appointment("appt-1")]),
        };
        var applicator = new RecordingApplicator
        {
            ResultFor = _ => new ApplySyncChangeResult(false, null, "PATIENT_NOT_READY", "Patient is not mapped in Core."),
        };
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(0, result.CreatedCount);
        Assert.Equal(0, result.FailedCount);
        Assert.Empty(api.LastAck!.Created!);
        Assert.Empty(api.LastAck.Errors!);
    }

    [Fact]
    public async Task Invalid_appointment_location_and_provider_are_logged_and_acknowledged_as_errors()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = PullAppointments(
                BatchId,
                created:
                [
                    Appointment("bad-location", locationId: "99", providerId: "15"),
                    Appointment("bad-provider", locationId: "7", providerId: "404"),
                ]),
        };
        var applicator = new RecordingApplicator
        {
            ResultFor = mobileId => mobileId == "bad-location"
                ? new ApplySyncChangeResult(false, null, "LOCATION_NOT_FOUND", "Core Location_ID not found in TB_Location.")
                : new ApplySyncChangeResult(false, null, "PROVIDER_NOT_FOUND", "Core Provider_ID not found in TB_Provider."),
        };
        var logs = new ListLogger();
        var engine = CreateEngine(Configured(directory.Path), api, applicator, logs);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal(0, result.CreatedCount);
        Assert.Equal(2, result.FailedCount);
        Assert.Empty(api.LastAck!.Created!);
        Assert.Equal("LOCATION_NOT_FOUND", api.LastAck.Errors![0].Code);
        Assert.Equal("PROVIDER_NOT_FOUND", api.LastAck.Errors[1].Code);
        Assert.Contains(logs.Messages, message => message.Contains("bad-location", StringComparison.Ordinal) && message.Contains("99", StringComparison.Ordinal));
        Assert.Contains(logs.Messages, message => message.Contains("bad-provider", StringComparison.Ordinal) && message.Contains("404", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Appointment_ack_failure_is_reported_after_the_row_is_applied()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = PullAppointments(BatchId, created: [Appointment("appt-1")]),
            AckResult = new ClinicHttpResult<object>(false, 500, null, "Clinic API ack failed."),
        };
        var applicator = new RecordingApplicator
        {
            ResultFor = _ => new ApplySyncChangeResult(true, "900", null, null),
        };
        var engine = CreateEngine(Configured(directory.Path), api, applicator);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal("Clinic API ack failed.", result.ErrorMessage);
        Assert.Equal(1, result.CreatedCount);
        Assert.Single(applicator.Calls);
        Assert.Equal(1, api.AckCount);
        Assert.Equal("900", Assert.Single(api.LastAck!.Created!).CoreId);
    }

    private static SqlException CreateSqlException(string message)
    {
        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var constructor = typeof(SqlError).GetConstructors(flags)
            .OrderByDescending(candidate => candidate.GetParameters().Length)
            .First();
        var arguments = constructor.GetParameters().Select(parameter => ArgumentFor(parameter, message)).ToArray();
        var error = constructor.Invoke(arguments);
        var errors = Activator.CreateInstance(typeof(SqlErrorCollection), nonPublic: true);
        typeof(SqlErrorCollection)
            .GetMethod("Add", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(errors, [error]);
        return (SqlException)typeof(SqlException)
            .GetMethod(
                "CreateException",
                BindingFlags.Static | BindingFlags.NonPublic,
                binder: null,
                types: [typeof(SqlErrorCollection), typeof(string)],
                modifiers: null)!
            .Invoke(null, [errors, "7.0.0"])!;
    }

    private static object? ArgumentFor(ParameterInfo parameter, string message)
    {
        if (parameter.Name?.Contains("message", StringComparison.OrdinalIgnoreCase) == true)
        {
            return message;
        }

        if (parameter.ParameterType == typeof(string))
        {
            return parameter.Name?.Contains("procedure", StringComparison.OrdinalIgnoreCase) == true
                ? "SP_ApplyPersonSync"
                : "server";
        }

        if (parameter.ParameterType == typeof(int))
        {
            return parameter.Name?.Contains("line", StringComparison.OrdinalIgnoreCase) == true ? 1 : 50000;
        }

        if (parameter.ParameterType == typeof(byte))
        {
            return parameter.Name?.Contains("class", StringComparison.OrdinalIgnoreCase) == true ? (byte)16 : (byte)1;
        }

        if (parameter.ParameterType == typeof(uint))
        {
            return (uint)0;
        }

        if (typeof(Exception).IsAssignableFrom(parameter.ParameterType))
        {
            return null;
        }

        if (parameter.HasDefaultValue)
        {
            return parameter.DefaultValue;
        }

        var signature = string.Join(
            ", ",
            ((MethodBase)parameter.Member).GetParameters().Select(item => item.ParameterType.Name + " " + item.Name));
        throw new InvalidOperationException($"Cannot build SqlError({signature}).");
    }

    private static ClinicPullSyncEngine CreateEngine(
        ClinicSettings settings,
        IClinicApiClient api,
        ISyncChangeApplicator applicator,
        ILogger<ClinicPullSyncEngine>? logger = null) =>
        new(settings, api, applicator, logger ?? NullLogger<ClinicPullSyncEngine>.Instance);

    private static ClinicSettings Configured(string directory, string? clinicCustomerId = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Clinic:BaseUrl"] = "https://clinic.example",
                ["Clinic:ApiKey"] = "test-key",
                ["Clinic:CustomerId"] = clinicCustomerId ?? CustomerId.ToString(),
            })
            .Build();
        return new ClinicSettings(configuration, directory);
    }

    private static ClinicHttpResult<CorePullResponse> Pull(Guid batchId, IReadOnlyList<JsonElement>? created = null) =>
        new(
            true,
            200,
            new CorePullResponse
            {
                CustomerId = CustomerId,
                BatchId = batchId,
                Changes =
                {
                    ["patients"] = new SyncTableChanges { Created = [.. created ?? []] },
                },
            },
            null);

    private static JsonElement Patient(string mobileId)
    {
        using var document = JsonDocument.Parse($$"""{"mobile_id":"{{mobileId}}"}""");
        return document.RootElement.Clone();
    }

    private sealed class FakeClinicApi : IClinicApiClient
    {
        public ClinicHttpResult<CorePullResponse> PullResult { get; init; } =
            new(true, 200, new CorePullResponse(), null);

        public bool BlockPullUntilCancelled { get; init; }

        public TaskCompletionSource PullStarted { get; } = new();

        public CoreAckRequest? LastAck { get; private set; }

        public ClinicHttpResult<object>? AckResult { get; init; }

        public int PullCount { get; private set; }

        public int AckCount { get; private set; }

        public async Task<ClinicHttpResult<CorePullResponse>> PullAsync(CorePullRequest request, CancellationToken cancellationToken)
        {
            PullCount++;
            PullStarted.TrySetResult();
            if (BlockPullUntilCancelled)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return PullResult;
        }

        public Task<ClinicHttpResult<object>> AckAsync(CoreAckRequest request, CancellationToken cancellationToken)
        {
            AckCount++;
            LastAck = request;
            return Task.FromResult(AckResult ?? new ClinicHttpResult<object>(true, 200, new object(), null));
        }
    }

    private static ClinicHttpResult<CorePullResponse> PullPersonsThenPatients(bool patientsFirst)
    {
        var changes = new Dictionary<string, SyncTableChanges>(StringComparer.OrdinalIgnoreCase);
        var patients = new SyncTableChanges { Created = [Patient("patient-1")] };
        var persons = new SyncTableChanges { Created = [Person("person-1", firstName: "Ada")] };
        if (patientsFirst)
        {
            changes["patients"] = patients;
            changes["persons"] = persons;
        }
        else
        {
            changes["persons"] = persons;
            changes["patients"] = patients;
        }

        return new ClinicHttpResult<CorePullResponse>(
            true,
            200,
            new CorePullResponse
            {
                CustomerId = CustomerId,
                BatchId = BatchId,
                Changes = changes,
            },
            null);
    }

    private static ClinicHttpResult<CorePullResponse> PullPersons(
        Guid batchId,
        IReadOnlyList<JsonElement>? created = null,
        IReadOnlyList<JsonElement>? updated = null,
        IReadOnlyList<JsonElement>? deleted = null) =>
        new(
            true,
            200,
            new CorePullResponse
            {
                CustomerId = CustomerId,
                BatchId = batchId,
                Changes =
                {
                    ["persons"] = new SyncTableChanges
                    {
                        Created = [.. created ?? []],
                        Updated = [.. updated ?? []],
                        Deleted = [.. deleted ?? []],
                    },
                },
            },
            null);

    private static ClinicHttpResult<CorePullResponse> PullAppointmentsFirst()
    {
        var changes = new Dictionary<string, SyncTableChanges>(StringComparer.OrdinalIgnoreCase)
        {
            ["appointments"] = new SyncTableChanges { Created = [Appointment("appt-1")] },
            ["patients"] = new SyncTableChanges { Created = [Patient("patient-1")] },
            ["persons"] = new SyncTableChanges { Created = [Person("person-1", firstName: "Ada")] },
        };
        return new ClinicHttpResult<CorePullResponse>(
            true,
            200,
            new CorePullResponse
            {
                CustomerId = CustomerId,
                BatchId = BatchId,
                Changes = changes,
            },
            null);
    }

    private static ClinicHttpResult<CorePullResponse> PullAppointments(
        Guid batchId,
        IReadOnlyList<JsonElement>? created = null,
        IReadOnlyList<JsonElement>? updated = null,
        IReadOnlyList<JsonElement>? deleted = null) =>
        new(
            true,
            200,
            new CorePullResponse
            {
                CustomerId = CustomerId,
                BatchId = batchId,
                Changes =
                {
                    ["appointments"] = new SyncTableChanges
                    {
                        Created = [.. created ?? []],
                        Updated = [.. updated ?? []],
                        Deleted = [.. deleted ?? []],
                    },
                },
            },
            null);

    private static JsonElement Appointment(string mobileId, string locationId = "7", string providerId = "15")
    {
        using var document = JsonDocument.Parse(
            $$"""{"mobile_id":"{{mobileId}}","patient_id":"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb","location_id":"{{locationId}}","provider_id":"{{providerId}}"}""");
        return document.RootElement.Clone();
    }

    private static JsonElement Person(string mobileId, string? coreId = null, string? firstName = null)
    {
        var core = coreId is null ? "" : $""" ,"core_id":"{coreId}" """;
        var name = firstName is null ? "" : $""" ,"first_name":"{firstName}" """;
        using var document = JsonDocument.Parse($$"""{"mobile_id":"{{mobileId}}"{{core}}{{name}}}""");
        return document.RootElement.Clone();
    }

    private sealed class RecordingApplicator : ISyncChangeApplicator
    {
        public List<(string Table, string Operation, string? MobileId)> Calls { get; } = [];

        public List<string> Order { get; } = [];

        public List<IReadOnlyList<PersonSyncRow>> PersonBatches { get; } = [];

        public Func<string?, ApplySyncChangeResult>? ResultFor { get; init; }

        public Func<IReadOnlyList<PersonSyncRow>, IReadOnlyList<PersonSyncApplyResult>>? PersonResultFor { get; init; }

        public Exception? PersonException { get; init; }

        public Task<ApplySyncChangeResult> ApplyAsync(
            Guid customerId,
            string table,
            string operation,
            JsonElement payload,
            string? mobileId,
            string? coreId,
            CancellationToken cancellationToken)
        {
            Calls.Add((table, operation, mobileId));
            Order.Add(table);
            var result = ResultFor?.Invoke(mobileId)
                ?? new ApplySyncChangeResult(true, "481", null, null);
            return Task.FromResult(result);
        }

        public List<Guid> PersonCustomers { get; } = [];

        public Task<IReadOnlyList<PersonSyncApplyResult>> ApplyPersonsAsync(
            Guid customerId,
            IReadOnlyList<PersonSyncRow> rows,
            CancellationToken cancellationToken)
        {
            PersonCustomers.Add(customerId);
            PersonBatches.Add(rows);
            Order.Add("persons");
            if (PersonException is not null)
            {
                throw PersonException;
            }

            if (PersonResultFor is not null)
            {
                return Task.FromResult(PersonResultFor(rows));
            }

            IReadOnlyList<PersonSyncApplyResult> results = rows
                .Select(row => new PersonSyncApplyResult(
                    row.MobileId,
                    row.Operation == PersonSyncBatch.Create ? "100" : row.CoreId,
                    row.Operation,
                    true,
                    null,
                    null))
                .ToArray();
            return Task.FromResult(results);
        }
    }

    private sealed class ListLogger : ILogger<ClinicPullSyncEngine>
    {
        public List<string> Messages { get; } = [];

        public IDisposable BeginScope<TState>(TState state)
            where TState : notnull =>
            NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception));

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();

            public void Dispose()
            {
            }
        }
    }
}
