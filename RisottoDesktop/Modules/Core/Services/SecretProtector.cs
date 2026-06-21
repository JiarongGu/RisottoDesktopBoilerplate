using System.Security.Cryptography;
using System.Text;

namespace RisottoDesktop.Modules.Core.Services;

/// <summary>
/// Encrypts/decrypts short secrets (API keys, tokens) at rest using Windows DPAPI scoped to the
/// current user. The ciphertext is base64 so it can sit inside JSON or a TEXT column.
///
/// This is the single reusable primitive for "store a secret on disk" — feature stores
/// (<see cref="ISecretStore"/>, the AI endpoint store, future credential stores) all go through it
/// instead of calling <see cref="ProtectedData"/> directly, so the crypto lives in one audited place.
/// DPAPI keys are machine+user bound, which is why the app's data folder stays portable for everything
/// EXCEPT secrets — a copied install re-prompts for keys rather than leaking them.
/// </summary>
public interface ISecretProtector
{
    /// <summary>Encrypt plaintext → base64 DPAPI blob.</summary>
    string Protect(string plaintext);

    /// <summary>Decrypt a base64 DPAPI blob produced by <see cref="Protect"/>.</summary>
    string Unprotect(string protectedBase64);
}

public sealed class DpapiSecretProtector : ISecretProtector
{
    public string Protect(string plaintext)
    {
        var bytes = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(plaintext), null, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(bytes);
    }

    public string Unprotect(string protectedBase64)
    {
        var bytes = ProtectedData.Unprotect(
            Convert.FromBase64String(protectedBase64), null, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(bytes);
    }
}
