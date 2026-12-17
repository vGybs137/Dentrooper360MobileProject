using System.Security.Cryptography;
using System.Text;

namespace Clinic.Application.Security.Crypto;

public static class SharedSecretComparer
{
    public static bool Equals(string? presented, string expected)
    {
        if (string.IsNullOrEmpty(presented) || string.IsNullOrEmpty(expected))
            return false;

        byte[] presentedHash = SHA256.HashData(Encoding.UTF8.GetBytes(presented));
        byte[] expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expected));

        return CryptographicOperations.FixedTimeEquals(presentedHash, expectedHash);
    }
}
