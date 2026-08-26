using System.Net;
using System.Text.Json;
using Clinic.Sync.Common.Helpers;
using Clinic.Tests.Infrastructure;
using Xunit;

namespace Clinic.Tests.Engine;

public sealed class MobilePullEngineTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly HttpClient _client;

    public MobilePullEngineTests(CorePushWebApplicationFactory factory)
    {
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Pull_FirstSync_ReturnsCreatedLocation()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        await PushLocation(customerId, coreId, "main");

        var (_, body) = await MobilePull(customerId, 0);
        JsonElement locations = Changes(body).GetProperty("locations");

        Assert.Equal(1, locations.GetProperty("created").GetArrayLength());
        Assert.Empty(locations.GetProperty("updated").EnumerateArray());
        Assert.Empty(locations.GetProperty("deleted").EnumerateArray());

        JsonElement record = locations.GetProperty("created")[0];
        Assert.Equal(ExpectedLocationId(customerId, coreId), record.GetProperty("id").GetString());
        Assert.Equal("Main", record.GetProperty("name_en").GetString());
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsUpdatedLocationOnly()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        await PushLocation(customerId, coreId, "main");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushLocationUpdate(customerId, coreId, "branch");

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement locations = Changes(secondPull).GetProperty("locations");

        Assert.Empty(locations.GetProperty("created").EnumerateArray());
        Assert.Equal(1, locations.GetProperty("updated").GetArrayLength());
        Assert.Empty(locations.GetProperty("deleted").EnumerateArray());
        Assert.Equal("Branch", locations.GetProperty("updated")[0].GetProperty("name_en").GetString());
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsDeletedLocationIdOnly()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();
        string locationId = ExpectedLocationId(customerId, coreId);

        await PushLocation(customerId, coreId, "main");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushLocationDelete(customerId, coreId);

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement locations = Changes(secondPull).GetProperty("locations");

        Assert.Empty(locations.GetProperty("created").EnumerateArray());
        Assert.Empty(locations.GetProperty("updated").EnumerateArray());
        Assert.Equal(1, locations.GetProperty("deleted").GetArrayLength());
        Assert.Equal(locationId, locations.GetProperty("deleted")[0].GetString());
    }

    [Fact]
    public async Task Pull_FirstSync_ReturnsCreatedAppointmentType()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        await PushAppointmentType(customerId, coreId, "checkup", 42);

        var (_, body) = await MobilePull(customerId, 0);
        JsonElement types = Changes(body).GetProperty("appointment_types");

        Assert.Equal(1, types.GetProperty("created").GetArrayLength());
        JsonElement record = types.GetProperty("created")[0];
        Assert.Equal(ExpectedCompositeId(customerId, coreId), record.GetProperty("id").GetString());
        Assert.Equal("Checkup", record.GetProperty("name_en").GetString());
        Assert.Equal(ColorHelper.ToHex(42), record.GetProperty("color").GetString());
    }

    [Fact]
    public async Task Pull_FirstSync_ReturnsCreatedPatient()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();

        await PushPerson(customerId, personId, firstName: "pat", fatherName: "michael", lastName: "doe");
        await PushPatient(customerId, patientId, personId);

        var (_, body) = await MobilePull(customerId, 0);
        JsonElement patients = Changes(body).GetProperty("patients");

        Assert.Equal(1, patients.GetProperty("created").GetArrayLength());
        JsonElement record = patients.GetProperty("created")[0];
        Assert.Equal(patientId, record.GetProperty("id").GetGuid());
        Assert.False(record.TryGetProperty("person_id", out _));
        Assert.False(record.TryGetProperty("currency_id", out _));
        Assert.Equal("Pat", record.GetProperty("first_name").GetString());
        Assert.Equal("Michael", record.GetProperty("father_name").GetString());
        Assert.Equal("Doe", record.GetProperty("last_name").GetString());
        Assert.True(record.GetProperty("is_active").GetBoolean());
        Assert.False(record.GetProperty("is_vip").GetBoolean());
        Assert.Equal(0, record.GetProperty("balance").GetInt32());
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsUpdatedPatientWhenPersonChanges()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string personCoreId = UniqueCoreId();

        await PushPerson(customerId, personId, personCoreId, "Jane");
        await PushPatient(customerId, patientId, personId);

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushPersonUpdate(customerId, personId, personCoreId, "Janet");

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement patients = Changes(secondPull).GetProperty("patients");

        Assert.Empty(patients.GetProperty("created").EnumerateArray());
        Assert.Equal(1, patients.GetProperty("updated").GetArrayLength());
        Assert.Empty(patients.GetProperty("deleted").EnumerateArray());
        Assert.Equal("Janet", patients.GetProperty("updated")[0].GetProperty("first_name").GetString());
    }

    [Fact]
    public async Task Pull_FirstSync_ReturnsCreatedAppointment()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        Guid appointmentId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string typeCoreId = UniqueCoreId();
        string locationCoreId = UniqueCoreId();

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushAppointmentType(customerId, typeCoreId, "checkup", 42);
        await PushLocation(customerId, locationCoreId, "main");
        await PushAppointment(
            customerId,
            appointmentId,
            providerCoreId,
            patientId,
            typeCoreId,
            locationCoreId,
            "checkup");

        var (_, body) = await MobilePull(customerId, 0);
        JsonElement appointments = Changes(body).GetProperty("appointments");

        Assert.Equal(1, appointments.GetProperty("created").GetArrayLength());
        JsonElement record = appointments.GetProperty("created")[0];
        Assert.Equal(appointmentId, record.GetProperty("id").GetGuid());
        Assert.Equal(ExpectedCompositeId(customerId, providerCoreId), record.GetProperty("provider_id").GetString());
        Assert.Equal(patientId, record.GetProperty("patient_id").GetGuid());
        Assert.Equal(ExpectedCompositeId(customerId, typeCoreId), record.GetProperty("type_id").GetString());
        Assert.Equal(ExpectedCompositeId(customerId, locationCoreId), record.GetProperty("location_id").GetString());
        Assert.Equal("Checkup", record.GetProperty("subject").GetString());
        Assert.Equal("New", record.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Number, record.GetProperty("start_time").ValueKind);
        Assert.Equal(JsonValueKind.Number, record.GetProperty("end_time").ValueKind);
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsUpdatedAppointmentOnly()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid appointmentId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string appointmentCoreId = UniqueCoreId();

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushAppointment(
            customerId,
            appointmentId,
            providerCoreId,
            appointmentCoreId: appointmentCoreId,
            subject: "checkup");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushAppointmentUpdate(customerId, appointmentId, providerCoreId, appointmentCoreId, "follow-up");

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement appointments = Changes(secondPull).GetProperty("appointments");

        Assert.Empty(appointments.GetProperty("created").EnumerateArray());
        Assert.Equal(1, appointments.GetProperty("updated").GetArrayLength());
        Assert.Empty(appointments.GetProperty("deleted").EnumerateArray());
        Assert.Equal("Follow-up", appointments.GetProperty("updated")[0].GetProperty("subject").GetString());
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsDeletedAppointmentIdOnly()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid appointmentId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string appointmentCoreId = UniqueCoreId();

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushAppointment(
            customerId,
            appointmentId,
            providerCoreId,
            appointmentCoreId: appointmentCoreId,
            subject: "checkup");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushAppointmentDelete(customerId, appointmentId, providerCoreId, appointmentCoreId);

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement appointments = Changes(secondPull).GetProperty("appointments");

        Assert.Empty(appointments.GetProperty("created").EnumerateArray());
        Assert.Empty(appointments.GetProperty("updated").EnumerateArray());
        Assert.Equal(1, appointments.GetProperty("deleted").GetArrayLength());
        Assert.Equal(appointmentId.ToString(), appointments.GetProperty("deleted")[0].GetString());
    }

    [Fact]
    public async Task Pull_FirstSync_ReturnsCreatedService()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string statusCoreId = UniqueCoreId();
        string serviceCoreId = UniqueCoreId();

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushServiceStatus(customerId, statusCoreId, "planned", 15);
        await PushService(
            customerId,
            serviceCoreId,
            providerCoreId,
            patientId,
            statusCoreId,
            "cleaning",
            120.5f,
            42);

        var (_, body) = await MobilePull(customerId, 0);
        JsonElement services = Changes(body).GetProperty("services");

        Assert.Equal(1, services.GetProperty("created").GetArrayLength());
        JsonElement record = services.GetProperty("created")[0];
        Assert.Equal(ExpectedCompositeId(customerId, serviceCoreId), record.GetProperty("id").GetString());
        Assert.Equal(ExpectedCompositeId(customerId, providerCoreId), record.GetProperty("provider_id").GetString());
        Assert.Equal(patientId, record.GetProperty("patient_id").GetGuid());
        Assert.False(record.TryGetProperty("status_id", out _));
        Assert.Equal("Planned", record.GetProperty("status").GetString());
        Assert.Equal("Cleaning", record.GetProperty("name_en").GetString());
        Assert.Equal(120.5f, record.GetProperty("fee").GetSingle());
        Assert.Equal(ColorHelper.ToHex(42), record.GetProperty("color").GetString());
        Assert.Equal(ColorHelper.ToHex(15), record.GetProperty("status_color").GetString());
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsUpdatedServiceOnly()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string statusCoreId = UniqueCoreId();
        string serviceCoreId = UniqueCoreId();

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushServiceStatus(customerId, statusCoreId, "planned");
        await PushService(customerId, serviceCoreId, providerCoreId, patientId, statusCoreId, "cleaning", 120.5f);

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushServiceUpdate(customerId, serviceCoreId, providerCoreId, patientId, statusCoreId, "whitening", 200f);

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement services = Changes(secondPull).GetProperty("services");

        Assert.Empty(services.GetProperty("created").EnumerateArray());
        Assert.Equal(1, services.GetProperty("updated").GetArrayLength());
        Assert.Empty(services.GetProperty("deleted").EnumerateArray());
        Assert.Equal("Whitening", services.GetProperty("updated")[0].GetProperty("name_en").GetString());
        Assert.Equal(200f, services.GetProperty("updated")[0].GetProperty("fee").GetSingle());
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsDeletedServiceIdOnly()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string statusCoreId = UniqueCoreId();
        string serviceCoreId = UniqueCoreId();
        string serviceId = ExpectedCompositeId(customerId, serviceCoreId);

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushServiceStatus(customerId, statusCoreId, "planned");
        await PushService(customerId, serviceCoreId, providerCoreId, patientId, statusCoreId, "cleaning", 120.5f);

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushServiceDelete(customerId, serviceCoreId);

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement services = Changes(secondPull).GetProperty("services");

        Assert.Empty(services.GetProperty("created").EnumerateArray());
        Assert.Empty(services.GetProperty("updated").EnumerateArray());
        Assert.Equal(1, services.GetProperty("deleted").GetArrayLength());
        Assert.Equal(serviceId, services.GetProperty("deleted")[0].GetString());
    }

    [Fact]
    public async Task Pull_FirstSync_ReturnsCreatedPayment()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string typeCoreId = UniqueCoreId();
        string methodCoreId = UniqueCoreId();
        string currencyCoreId = UniqueCoreId();
        string statusCoreId = UniqueCoreId();
        string paymentCoreId = UniqueCoreId();

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushPaymentLookups(customerId, typeCoreId, methodCoreId, currencyCoreId, statusCoreId);
        await PushPayment(
            customerId,
            paymentCoreId,
            providerCoreId,
            patientId,
            typeCoreId,
            methodCoreId,
            currencyCoreId,
            statusCoreId,
            1500);

        var (_, body) = await MobilePull(customerId, 0);
        JsonElement payments = Changes(body).GetProperty("payments");

        Assert.Equal(1, payments.GetProperty("created").GetArrayLength());
        JsonElement record = payments.GetProperty("created")[0];
        Assert.Equal(ExpectedCompositeId(customerId, paymentCoreId), record.GetProperty("id").GetString());
        Assert.Equal(ExpectedCompositeId(customerId, providerCoreId), record.GetProperty("provider_id").GetString());
        Assert.Equal(patientId, record.GetProperty("patient_id").GetGuid());
        Assert.False(record.TryGetProperty("type_id", out _));
        Assert.False(record.TryGetProperty("method_id", out _));
        Assert.False(record.TryGetProperty("currency_id", out _));
        Assert.False(record.TryGetProperty("status_id", out _));
        Assert.Equal("Cash", record.GetProperty("type").GetString());
        Assert.Equal("Card", record.GetProperty("method").GetString());
        Assert.Equal("USD", record.GetProperty("currency").GetString());
        Assert.Equal("Completed", record.GetProperty("status").GetString());
        Assert.Equal(1500, record.GetProperty("amount").GetInt32());
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsUpdatedPaymentOnly()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string typeCoreId = UniqueCoreId();
        string methodCoreId = UniqueCoreId();
        string currencyCoreId = UniqueCoreId();
        string statusCoreId = UniqueCoreId();
        string paymentCoreId = UniqueCoreId();

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushPaymentLookups(customerId, typeCoreId, methodCoreId, currencyCoreId, statusCoreId);
        await PushPayment(
            customerId,
            paymentCoreId,
            providerCoreId,
            patientId,
            typeCoreId,
            methodCoreId,
            currencyCoreId,
            statusCoreId,
            1500);

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushPaymentUpdate(
            customerId,
            paymentCoreId,
            providerCoreId,
            patientId,
            typeCoreId,
            methodCoreId,
            currencyCoreId,
            statusCoreId,
            2500);

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement payments = Changes(secondPull).GetProperty("payments");

        Assert.Empty(payments.GetProperty("created").EnumerateArray());
        Assert.Equal(1, payments.GetProperty("updated").GetArrayLength());
        Assert.Empty(payments.GetProperty("deleted").EnumerateArray());
        Assert.Equal(2500, payments.GetProperty("updated")[0].GetProperty("amount").GetInt32());
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsDeletedPaymentIdOnly()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string typeCoreId = UniqueCoreId();
        string methodCoreId = UniqueCoreId();
        string currencyCoreId = UniqueCoreId();
        string statusCoreId = UniqueCoreId();
        string paymentCoreId = UniqueCoreId();
        string paymentId = ExpectedCompositeId(customerId, paymentCoreId);

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushPaymentLookups(customerId, typeCoreId, methodCoreId, currencyCoreId, statusCoreId);
        await PushPayment(
            customerId,
            paymentCoreId,
            providerCoreId,
            patientId,
            typeCoreId,
            methodCoreId,
            currencyCoreId,
            statusCoreId,
            1500);

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushPaymentDelete(customerId, paymentCoreId);

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement payments = Changes(secondPull).GetProperty("payments");

        Assert.Empty(payments.GetProperty("created").EnumerateArray());
        Assert.Empty(payments.GetProperty("updated").EnumerateArray());
        Assert.Equal(1, payments.GetProperty("deleted").GetArrayLength());
        Assert.Equal(paymentId, payments.GetProperty("deleted")[0].GetString());
    }

    [Fact]
    public async Task Pull_FirstSync_ReturnsCreatedRecall()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string recallCoreId = UniqueCoreId();

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushRecall(customerId, recallCoreId, providerCoreId, patientId, "cleaning");

        var (_, body) = await MobilePull(customerId, 0);
        JsonElement recalls = Changes(body).GetProperty("recalls");

        Assert.Equal(1, recalls.GetProperty("created").GetArrayLength());
        JsonElement record = recalls.GetProperty("created")[0];
        Assert.Equal(ExpectedCompositeId(customerId, recallCoreId), record.GetProperty("id").GetString());
        Assert.Equal(ExpectedCompositeId(customerId, providerCoreId), record.GetProperty("provider_id").GetString());
        Assert.Equal(patientId, record.GetProperty("patient_id").GetGuid());
        Assert.Equal("Cleaning", record.GetProperty("service_name_en").GetString());
        Assert.Equal(6, record.GetProperty("interval").GetInt32());
        Assert.Equal(1, record.GetProperty("reminder_interval").GetInt32());
        Assert.True(record.GetProperty("is_active").GetBoolean());
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsUpdatedRecallOnly()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string recallCoreId = UniqueCoreId();

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushRecall(customerId, recallCoreId, providerCoreId, patientId, "cleaning");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushRecallUpdate(customerId, recallCoreId, providerCoreId, patientId, "whitening");

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement recalls = Changes(secondPull).GetProperty("recalls");

        Assert.Empty(recalls.GetProperty("created").EnumerateArray());
        Assert.Equal(1, recalls.GetProperty("updated").GetArrayLength());
        Assert.Empty(recalls.GetProperty("deleted").EnumerateArray());
        Assert.Equal("Whitening", recalls.GetProperty("updated")[0].GetProperty("service_name_en").GetString());
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsDeletedRecallIdOnly()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string recallCoreId = UniqueCoreId();
        string recallId = ExpectedCompositeId(customerId, recallCoreId);

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushRecall(customerId, recallCoreId, providerCoreId, patientId, "cleaning");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushRecallDelete(customerId, recallCoreId);

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement recalls = Changes(secondPull).GetProperty("recalls");

        Assert.Empty(recalls.GetProperty("created").EnumerateArray());
        Assert.Empty(recalls.GetProperty("updated").EnumerateArray());
        Assert.Equal(1, recalls.GetProperty("deleted").GetArrayLength());
        Assert.Equal(recallId, recalls.GetProperty("deleted")[0].GetString());
    }

    [Fact]
    public async Task Pull_NoChangesSinceTimestamp_ReturnsEmptyLocations()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        await PushLocation(customerId, coreId, "main");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        var (_, secondPull) = await MobilePull(customerId, timestamp);

        Assert.False(Changes(secondPull).TryGetProperty("locations", out _));
    }

    [Fact]
    public async Task Pull_MigrationTable_ReturnsAllRecallsEvenWhenIncrementalIsEmpty()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string recallCoreId = UniqueCoreId();
        string recallId = ExpectedCompositeId(customerId, recallCoreId);

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushRecall(customerId, recallCoreId, providerCoreId, patientId, "migration recall");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        var (_, body) = await MobilePullWithMigration(
            customerId,
            timestamp,
            schemaVersion: 2,
            """
            {
              "from": 1,
              "tables": ["recalls"],
              "columns": []
            }
            """);

        JsonElement recalls = Changes(body).GetProperty("recalls");
        Assert.Equal(1, recalls.GetProperty("updated").GetArrayLength());
        Assert.Equal(recallId, recalls.GetProperty("updated")[0].GetProperty("id").GetString());
    }

    [Fact]
    public async Task Pull_MigrationColumn_ReturnsPatientsWithProfilePhotoWhenIncrementalIsEmpty()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string personCoreId = UniqueCoreId();
        const string profilePhoto = "AQID";

        await PushPerson(customerId, personId, personCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushPersonUpdateWithPhoto(customerId, personId, personCoreId, "Pat", profilePhoto);

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        var (_, body) = await MobilePullWithMigration(
            customerId,
            timestamp,
            schemaVersion: 2,
            """
            {
              "from": 1,
              "tables": [],
              "columns": [
                {
                  "table": "patients",
                  "columns": ["profile_photo"]
                }
              ]
            }
            """);

        JsonElement patients = Changes(body).GetProperty("patients");
        Assert.Equal(1, patients.GetProperty("updated").GetArrayLength());
        Assert.Equal(profilePhoto, patients.GetProperty("updated")[0].GetProperty("profile_photo").GetString());
    }

    [Fact]
    public async Task Pull_Migration_IgnoresUnsupportedTablesAndColumns()
    {
        Guid customerId = Guid.NewGuid();

        var (_, body) = await MobilePullWithMigration(
            customerId,
            lastPulledAt: 0,
            schemaVersion: 2,
            """
            {
              "from": 1,
              "tables": ["titles"],
              "columns": [
                {
                  "table": "patients",
                  "columns": ["secret_field"]
                }
              ]
            }
            """);

        Assert.Empty(Changes(body).EnumerateObject());
    }

    private async Task PushPersonUpdateWithPhoto(
        Guid customerId,
        Guid personId,
        string personCoreId,
        string firstName,
        string profilePhoto)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "persons": { "updated": [{ "mobile_id": "{{personId}}", "core_id": "{{personCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-02T00:00:00Z", "first_name": "{{firstName}}", "profile_photo": "{{profilePhoto}}" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<(HttpResponseMessage Response, JsonDocument Body)> MobilePullWithMigration(
        Guid customerId,
        long lastPulledAt,
        int schemaVersion,
        string migrationJson)
    {
        return await CorePushHttp.PostMobilePullAsync(
            _client,
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": {{lastPulledAt}},
              "schema_version": {{schemaVersion}},
              "migration": {{migrationJson}}
            }
            """);
    }

    private async Task PushPerson(
        Guid customerId,
        Guid personId,
        string? coreId = null,
        string firstName = "pat",
        string? fatherName = null,
        string? lastName = null)
    {
        coreId ??= UniqueCoreId();
        string optionalFields = string.Empty;
        if (fatherName is not null)
            optionalFields += ", \"father_name\": \"" + fatherName + "\"";
        if (lastName is not null)
            optionalFields += ", \"last_name\": \"" + lastName + "\"";

        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "persons": { "created": [{ "mobile_id": "{{personId}}", "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "first_name": "{{firstName}}"{{optionalFields}} }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushPersonUpdate(Guid customerId, Guid personId, string personCoreId, string firstName)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "persons": { "updated": [{ "mobile_id": "{{personId}}", "core_id": "{{personCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-02T00:00:00Z", "first_name": "{{firstName}}" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushPatient(Guid customerId, Guid patientId, Guid personId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "patients": { "created": [{ "mobile_id": "{{patientId}}", "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "person_id": "{{personId}}" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushProvider(Guid customerId, Guid personId, string providerCoreId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "providers": { "created": [{ "core_id": "{{providerCoreId}}", "created_at": "2026-01-01T00:00:00Z", "person_id": "{{personId}}", "username": "docone", "password": "secret", "working_hours_start": "08:00:00", "working_hours_end": "17:00:00" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushAppointment(
        Guid customerId,
        Guid appointmentId,
        string providerCoreId,
        Guid? patientId = null,
        string? typeCoreId = null,
        string? locationCoreId = null,
        string subject = "checkup",
        string? appointmentCoreId = null)
    {
        appointmentCoreId ??= UniqueCoreId();
        string optionalFields = string.Empty;
        if (patientId is not null)
            optionalFields += ", \"patient_id\": \"" + patientId + "\"";
        if (typeCoreId is not null)
            optionalFields += ", \"type_id\": \"" + typeCoreId + "\"";
        if (locationCoreId is not null)
            optionalFields += ", \"location_id\": \"" + locationCoreId + "\"";

        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "appointments": { "created": [{ "mobile_id": "{{appointmentId}}", "core_id": "{{appointmentCoreId}}", "created_at": "2026-01-01T00:00:00Z", "provider_id": "{{providerCoreId}}"{{optionalFields}}, "subject": "{{subject}}", "start_time": "2026-08-14T08:00:00Z", "end_time": "2026-08-14T08:30:00Z" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushAppointmentUpdate(
        Guid customerId,
        Guid appointmentId,
        string providerCoreId,
        string appointmentCoreId,
        string subject)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "appointments": { "updated": [{ "mobile_id": "{{appointmentId}}", "core_id": "{{appointmentCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-02T00:00:00Z", "provider_id": "{{providerCoreId}}", "subject": "{{subject}}", "start_time": "2026-08-14T08:00:00Z", "end_time": "2026-08-14T08:30:00Z" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushAppointmentDelete(
        Guid customerId,
        Guid appointmentId,
        string providerCoreId,
        string appointmentCoreId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "appointments": { "deleted": [{ "mobile_id": "{{appointmentId}}", "core_id": "{{appointmentCoreId}}", "created_at": "2026-01-01T00:00:00Z", "deleted_at": "2026-01-03T00:00:00Z", "provider_id": "{{providerCoreId}}", "subject": "checkup", "start_time": "2026-08-14T08:00:00Z", "end_time": "2026-08-14T08:30:00Z" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushServiceStatus(Guid customerId, string statusCoreId, string nameEn, int? color = null)
    {
        string colorJson = color is null ? string.Empty : $$""", "color": {{color}}""";
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "service_statuses": { "created": [{ "core_id": "{{statusCoreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "{{nameEn}}"{{colorJson}} }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushService(
        Guid customerId,
        string serviceCoreId,
        string providerCoreId,
        Guid patientId,
        string statusCoreId,
        string nameEn,
        float fee,
        int? color = null)
    {
        string colorJson = color is null ? string.Empty : $$""", "color": {{color}}""";
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "services": { "created": [{ "core_id": "{{serviceCoreId}}", "created_at": "2026-01-01T00:00:00Z", "provider_id": "{{providerCoreId}}", "patient_id": "{{patientId}}", "status_id": "{{statusCoreId}}", "name_en": "{{nameEn}}", "date": "2026-08-14T08:00:00Z", "fee": {{fee}}{{colorJson}} }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushServiceUpdate(
        Guid customerId,
        string serviceCoreId,
        string providerCoreId,
        Guid patientId,
        string statusCoreId,
        string nameEn,
        float fee)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "services": { "updated": [{ "core_id": "{{serviceCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-02T00:00:00Z", "provider_id": "{{providerCoreId}}", "patient_id": "{{patientId}}", "status_id": "{{statusCoreId}}", "name_en": "{{nameEn}}", "date": "2026-08-14T08:00:00Z", "fee": {{fee}} }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushServiceDelete(Guid customerId, string serviceCoreId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "services": { "deleted": [{ "core_id": "{{serviceCoreId}}", "created_at": "2026-01-01T00:00:00Z", "deleted_at": "2026-01-03T00:00:00Z" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushPaymentLookups(
        Guid customerId,
        string typeCoreId,
        string methodCoreId,
        string currencyCoreId,
        string statusCoreId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""
                {
                  "payment_types": { "created": [{ "core_id": "{{typeCoreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "cash" }] },
                  "payment_methods": { "created": [{ "core_id": "{{methodCoreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "card" }] },
                  "currencies": { "created": [{ "core_id": "{{currencyCoreId}}", "created_at": "2026-01-01T00:00:00Z", "symbol": "USD" }] },
                  "payment_statuses": { "created": [{ "core_id": "{{statusCoreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "completed" }] }
                }
                """));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushPayment(
        Guid customerId,
        string paymentCoreId,
        string providerCoreId,
        Guid patientId,
        string typeCoreId,
        string methodCoreId,
        string currencyCoreId,
        string statusCoreId,
        int amount)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "payments": { "created": [{ "core_id": "{{paymentCoreId}}", "created_at": "2026-01-01T00:00:00Z", "provider_id": "{{providerCoreId}}", "patient_id": "{{patientId}}", "type_id": "{{typeCoreId}}", "method_id": "{{methodCoreId}}", "currency_id": "{{currencyCoreId}}", "status_id": "{{statusCoreId}}", "amount": {{amount}}, "date": "2026-08-14T10:00:00Z" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushPaymentUpdate(
        Guid customerId,
        string paymentCoreId,
        string providerCoreId,
        Guid patientId,
        string typeCoreId,
        string methodCoreId,
        string currencyCoreId,
        string statusCoreId,
        int amount)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "payments": { "updated": [{ "core_id": "{{paymentCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-02T00:00:00Z", "provider_id": "{{providerCoreId}}", "patient_id": "{{patientId}}", "type_id": "{{typeCoreId}}", "method_id": "{{methodCoreId}}", "currency_id": "{{currencyCoreId}}", "status_id": "{{statusCoreId}}", "amount": {{amount}}, "date": "2026-08-14T10:00:00Z" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushPaymentDelete(Guid customerId, string paymentCoreId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "payments": { "deleted": [{ "core_id": "{{paymentCoreId}}", "created_at": "2026-01-01T00:00:00Z", "deleted_at": "2026-01-03T00:00:00Z" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushRecall(
        Guid customerId,
        string recallCoreId,
        string providerCoreId,
        Guid patientId,
        string serviceNameEn)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "recalls": { "created": [{ "core_id": "{{recallCoreId}}", "created_at": "2026-01-01T00:00:00Z", "provider_id": "{{providerCoreId}}", "patient_id": "{{patientId}}", "service_name_en": "{{serviceNameEn}}", "interval": 6, "reminder_interval": 1, "date": "2026-08-14T08:00:00Z", "due_date": "2027-02-14T08:00:00Z" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushRecallUpdate(
        Guid customerId,
        string recallCoreId,
        string providerCoreId,
        Guid patientId,
        string serviceNameEn)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "recalls": { "updated": [{ "core_id": "{{recallCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-02T00:00:00Z", "provider_id": "{{providerCoreId}}", "patient_id": "{{patientId}}", "service_name_en": "{{serviceNameEn}}", "interval": 6, "reminder_interval": 1, "date": "2026-08-14T08:00:00Z", "due_date": "2027-02-14T08:00:00Z" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushRecallDelete(Guid customerId, string recallCoreId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "recalls": { "deleted": [{ "core_id": "{{recallCoreId}}", "created_at": "2026-01-01T00:00:00Z", "deleted_at": "2026-01-03T00:00:00Z" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushAppointmentType(Guid customerId, string coreId, string nameEn, int color)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "appointment_types": { "created": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "{{nameEn}}", "color": {{color}} }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushLocation(Guid customerId, string coreId, string nameEn)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "locations": { "created": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "{{nameEn}}" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushLocationUpdate(Guid customerId, string coreId, string nameEn)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "locations": { "updated": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-02T00:00:00Z", "name_en": "{{nameEn}}" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushLocationDelete(Guid customerId, string coreId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "locations": { "deleted": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "deleted_at": "2026-01-03T00:00:00Z" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<(HttpResponseMessage Response, JsonDocument Body)> MobilePull(Guid customerId, long lastPulledAt)
    {
        return await CorePushHttp.PostMobilePullAsync(
            _client,
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": {{lastPulledAt}}
            }
            """);
    }

    private static JsonElement Changes(JsonDocument body) => CorePushHttp.Data(body).GetProperty("changes");

    private static string ExpectedCompositeId(Guid customerId, string coreId) => $"{customerId}@{coreId}";

    private static string ExpectedLocationId(Guid customerId, string coreId) => ExpectedCompositeId(customerId, coreId);

    private static string UniqueCoreId() => Guid.NewGuid().ToString("N")[..12];
}
