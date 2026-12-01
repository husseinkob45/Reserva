using System.Security.Cryptography;
using System.Text;

namespace DevicesApp.Security;

public static class PasswordHashing
{
    public static string Hash(string password)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
    }

    public static bool Verify(string password, string expectedHash)
    {
        if (password.Length > 256 || expectedHash.Length != 64)
        {
            return false;
        }

        var actualHash = Encoding.ASCII.GetBytes(Hash(password));
        var storedHash = Encoding.ASCII.GetBytes(expectedHash.ToUpperInvariant());
        return CryptographicOperations.FixedTimeEquals(actualHash, storedHash);
    }
}
