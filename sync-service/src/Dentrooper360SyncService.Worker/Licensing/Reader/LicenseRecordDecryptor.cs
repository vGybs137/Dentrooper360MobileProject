using Dentrooper360SyncService.Worker.Cryptography;

namespace Dentrooper360SyncService.Worker.Licensing.Reader;

internal static class LicenseRecordDecryptor
{
    public static IReadOnlyList<DecryptedLicenseDataRecord> Decrypt(
        ITripleDesCipher cipher,
        IReadOnlyList<EncryptedLicenseDataRecord> data)
    {
        var decrypted = new List<DecryptedLicenseDataRecord>(data.Count);
        foreach (var item in data)
        {
            decrypted.Add(new DecryptedLicenseDataRecord(
                Required(cipher, item.Column1),
                Required(cipher, item.Column2),
                Optional(cipher, item.Column3),
                Optional(cipher, item.Column4),
                Optional(cipher, item.Column5),
                Optional(cipher, item.Column6)));
        }

        return decrypted;
    }

    private static string Required(ITripleDesCipher cipher, object? value)
    {
        if (value is null or DBNull)
        {
            throw new InvalidOperationException("License column is missing.");
        }

        return cipher.Decrypt(RowBytes(value));
    }

    private static string? Optional(ITripleDesCipher cipher, object? value)
    {
        if (value is null or DBNull)
        {
            return null;
        }

        return cipher.Decrypt(RowBytes(value));
    }

    private static byte[] RowBytes(object value) => value switch
    {
        byte[] bytes => bytes,
        string text => Convert.FromBase64String(text),
        _ => throw new InvalidOperationException($"License column type '{value.GetType().Name}' cannot be decrypted."),
    };
}
