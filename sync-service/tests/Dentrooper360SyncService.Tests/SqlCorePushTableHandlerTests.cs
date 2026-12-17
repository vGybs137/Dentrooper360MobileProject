using System.Data;
using System.Globalization;
using System.Text.Json;
using Dentrooper360SyncService.Worker.Sync.Core.Push.Sql;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class SqlCorePushTableHandlerTests
{
    [Fact]
    public void ReadChange_maps_operation_and_snake_case_payload_fields()
    {
        var record = new FakeRecord(
            ("OutboxId", 42L),
            ("Operation", (byte)0),
            ("mobile_id", "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            ("core_id", "15"),
            ("first_name", "Ada"),
            ("is_active", true),
            ("profile_photo", null));

        var change = SqlCorePushTableHandler.ReadChange(record);

        Assert.Equal(0, change.Operation);
        Assert.Equal("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee", change.Payload.GetProperty("mobile_id").GetString());
        Assert.Equal("15", change.Payload.GetProperty("core_id").GetString());
        Assert.Equal("Ada", change.Payload.GetProperty("first_name").GetString());
        Assert.True(change.Payload.GetProperty("is_active").GetBoolean());
        Assert.False(change.Payload.TryGetProperty("OutboxId", out _));
        Assert.False(change.Payload.TryGetProperty("Operation", out _));
        Assert.False(change.Payload.TryGetProperty("profile_photo", out _));
    }

    [Fact]
    public void ReadChange_normalizes_date_only_values()
    {
        var record = new FakeRecord(
            ("Operation", (byte)1),
            ("core_id", "9"),
            ("birth_date", new DateTime(1990, 5, 1)));

        var change = SqlCorePushTableHandler.ReadChange(record);

        Assert.Equal(1, change.Operation);
        Assert.Equal(JsonValueKind.String, change.Payload.GetProperty("birth_date").ValueKind);
        Assert.Equal("1990-05-01", change.Payload.GetProperty("birth_date").GetString());
    }

    private sealed class FakeRecord(params (string Name, object? Value)[] fields) : IDataRecord
    {
        public int FieldCount => fields.Length;

        public object this[int i] => GetValue(i);

        public object this[string name] => GetValue(GetOrdinal(name));

        public string GetName(int i) => fields[i].Name;

        public int GetOrdinal(string name)
        {
            for (var i = 0; i < fields.Length; i++)
            {
                if (string.Equals(fields[i].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            throw new IndexOutOfRangeException(name);
        }

        public bool IsDBNull(int i) => fields[i].Value is null or DBNull;

        public object GetValue(int i) => fields[i].Value ?? DBNull.Value;

        public string GetDataTypeName(int i) => GetFieldType(i).Name;

        public Type GetFieldType(int i) => fields[i].Value?.GetType() ?? typeof(object);

        public int GetValues(object[] values)
        {
            var count = Math.Min(values.Length, fields.Length);
            for (var i = 0; i < count; i++)
            {
                values[i] = GetValue(i);
            }

            return count;
        }

        public bool GetBoolean(int i) => Convert.ToBoolean(GetValue(i), CultureInfo.InvariantCulture);

        public byte GetByte(int i) => Convert.ToByte(GetValue(i), CultureInfo.InvariantCulture);

        public long GetBytes(int i, long fieldOffset, byte[]? buffer, int bufferoffset, int length) =>
            throw new NotSupportedException();

        public char GetChar(int i) => Convert.ToChar(GetValue(i), CultureInfo.InvariantCulture);

        public long GetChars(int i, long fieldoffset, char[]? buffer, int bufferoffset, int length) =>
            throw new NotSupportedException();

        public Guid GetGuid(int i) => (Guid)GetValue(i);

        public short GetInt16(int i) => Convert.ToInt16(GetValue(i), CultureInfo.InvariantCulture);

        public int GetInt32(int i) => Convert.ToInt32(GetValue(i), CultureInfo.InvariantCulture);

        public long GetInt64(int i) => Convert.ToInt64(GetValue(i), CultureInfo.InvariantCulture);

        public float GetFloat(int i) => Convert.ToSingle(GetValue(i), CultureInfo.InvariantCulture);

        public double GetDouble(int i) => Convert.ToDouble(GetValue(i), CultureInfo.InvariantCulture);

        public string GetString(int i) => Convert.ToString(GetValue(i), CultureInfo.InvariantCulture)!;

        public decimal GetDecimal(int i) => Convert.ToDecimal(GetValue(i), CultureInfo.InvariantCulture);

        public DateTime GetDateTime(int i) => Convert.ToDateTime(GetValue(i), CultureInfo.InvariantCulture);

        public IDataReader GetData(int i) => throw new NotSupportedException();
    }
}
