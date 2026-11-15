using System.Text.Json;
using Clinic.Sync.Common.Serialization;
using Clinic.Sync.Mobile.Pull.Records;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class MobilePullPatientRecordSerializationTests
{
    [Fact]
    public void Serialize_IncludesFatherName()
    {
        var record = new MobilePullPatientRecord
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            FirstName = "Pat",
            FatherName = "Michael",
            LastName = "Doe",
            IsActive = true
        };

        string json = JsonSerializer.Serialize(record, MobileSyncJsonSerializerOptions.Create());
        using JsonDocument document = JsonDocument.Parse(json);

        Assert.Equal("Michael", document.RootElement.GetProperty("father_name").GetString());
        Assert.Equal("Pat", document.RootElement.GetProperty("first_name").GetString());
        Assert.Equal("Doe", document.RootElement.GetProperty("last_name").GetString());
    }
}
