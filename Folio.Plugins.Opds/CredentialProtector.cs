// Folio.Plugins.Opds/CredentialProtector.cs

using System.Security.Cryptography;
using System.Text;

namespace Folio.Plugins.Opds;

/// <summary>Encrypts catalog passwords with Windows DPAPI, bound to the current Windows user.</summary>
internal static class CredentialProtector {
    private static readonly byte[] Entropy = "Folio.Opds"u8.ToArray();

    /// <summary>Returns the Base64 ciphertext of a password; an empty password stays empty.</summary>
    public static string Protect(string plain) =>
        plain.Length == 0
            ? string.Empty
            : Convert.ToBase64String(ProtectedData.Protect(
                Encoding.UTF8.GetBytes(plain), Entropy, DataProtectionScope.CurrentUser));

    /// <summary>
    /// Returns the plain password, or an empty string when the value is empty or cannot be decrypted
    /// (for example the settings were copied from another Windows account).
    /// </summary>
    public static string Unprotect(string protectedValue) {
        if (protectedValue.Length == 0) return string.Empty;

        try {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(
                Convert.FromBase64String(protectedValue), Entropy, DataProtectionScope.CurrentUser));
        } catch (Exception ex) when (ex is CryptographicException or FormatException) {
            return string.Empty;
        }
    }
}
