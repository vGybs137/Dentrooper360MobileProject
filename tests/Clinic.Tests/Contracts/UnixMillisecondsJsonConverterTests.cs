using System.Text.Json;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Serialization;
using Clinic.Sync.Mobile.Pull.Records;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class UnixMillisecondsJsonConverterTests
{
    private static readonly JsonSerializerOptions JsonOptions = MobileSyncJsonSerializerOptions.Create();

    [Fact]
    public void Serialize_AppointmentRecord_WritesUnixMilliseconds()
    {
        var startTime = new DateTimeOffset(2026, 8, 14, 8, 0, 0, TimeSpan.Zero);
        var endTime = startTime.AddMinutes(30);
        var record = new MobilePullAppointmentRecord
        {
            Id = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
            ProviderId = "customer@provider",
            Subject = "Checkup",
            Status = "New",
            StartTime = startTime,
            EndTime = endTime
        };

        JsonElement element = JsonSerializer.SerializeToElement(record, JsonOptions);

        Assert.Equal(TimeHelper.ToUnixMilliseconds(startTime), element.GetProperty("start_time").GetInt64());
        Assert.Equal(TimeHelper.ToUnixMilliseconds(endTime), element.GetProperty("end_time").GetInt64());
    }

    [Fact]
    public void Deserialize_AppointmentRecord_AcceptsUnixMilliseconds()
    {
        long startUnix = TimeHelper.ToUnixMilliseconds(new DateTimeOffset(2026, 8, 14, 8, 0, 0, TimeSpan.Zero));
        long endUnix = startUnix + 1_800_000;

        var record = JsonSerializer.Deserialize<MobilePullAppointmentRecord>(
            $$"""
            {
              "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
              "provider_id": "customer@provider",
              "subject": "Checkup",
              "status": "New",
              "start_time": {{startUnix}},
              "end_time": {{endUnix}}
            }
            """,
            JsonOptions);

        Assert.NotNull(record);
        Assert.Equal(TimeHelper.FromUnixMilliseconds(startUnix), record.StartTime);
        Assert.Equal(TimeHelper.FromUnixMilliseconds(endUnix), record.EndTime);
    }

    [Fact]
    public void Deserialize_PatientRecord_AcceptsUnixMillisecondsForBirthDate()
    {
        var birthDate = new DateOnly(1990, 5, 15);
        long birthUnix = TimeHelper.ToUnixMilliseconds(birthDate);

        var record = JsonSerializer.Deserialize<MobilePullPatientRecord>(
            $$"""
            {
              "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
              "is_vip": false,
              "balance": 0,
              "is_active": true,
              "birth_date": {{birthUnix}}
            }
            """,
            JsonOptions);

        Assert.NotNull(record);
        Assert.Equal(birthDate, record.BirthDate);
    }
}
