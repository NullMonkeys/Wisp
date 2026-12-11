using System.Security.Cryptography;
using System.Text;

namespace Wisp.API.Auth.ApiKeys;

internal static class ApiKeySecret
{
    public const string Scheme = "wisp_";

    private const int SecretBytes = 32;
    private const int VisibleLength = 8;

    private static int Length => Scheme.Length + (SecretBytes * 2);

    public static string Generate() => Scheme + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(SecretBytes));

    public static bool IsWellFormed(string key) =>
        key.Length == Length
        && key.StartsWith(Scheme, StringComparison.Ordinal)
        && key[Scheme.Length..].All(char.IsAsciiHexDigitLower);

    public static string PrefixOf(string key) => key[..(Scheme.Length + VisibleLength)];

    public static byte[] Hash(string key) => SHA256.HashData(Encoding.ASCII.GetBytes(key));
}
