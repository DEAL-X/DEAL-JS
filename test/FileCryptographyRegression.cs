using System;
using System.IO;
using MiMFa.Core.Cryptographies;

internal static class FileCryptographRegression
{
    public static void Run()
    {
        const string secret = "test-only-deal-file-key-material-2026";
        const string original = "{\"model\":\"gpt-4.1-mini\",\"system\":\"hello\"}";

        var encrypted = FileCryptography.Encrypt(original, secret, FileCryptography.DefaultMethod);
        if (!encrypted.StartsWith("DEAL-FC:", StringComparison.Ordinal))
            throw new InvalidOperationException("Encrypted file envelope version marker is missing.");

        var decrypted = FileCryptography.Decrypt(encrypted, secret, FileCryptography.DefaultMethod);
        if (!string.Equals(original, decrypted, StringComparison.Ordinal))
            throw new InvalidOperationException("Encrypted file round-trip did not preserve the original text.");

        ExpectCryptographicFailure(
            () => FileCryptography.Decrypt(encrypted, "a-different-secret-key-material", FileCryptography.DefaultMethod),
            "Decrypting with a different key should fail.");

        var payload = Convert.FromBase64String(encrypted.Substring("DEALENC1:".Length));
        payload[payload.Length - 1] ^= 0x01;
        var tampered = "DEALENC1:" + Convert.ToBase64String(payload);
        ExpectCryptographicFailure(
            () => FileCryptography.Decrypt(tampered, secret, FileCryptography.DefaultMethod),
            "Decrypting tampered ciphertext should fail.");

        ExpectCryptographicFailure(
            () => FileCryptography.Encrypt(original, secret, "AES-256-CBC"),
            "An unauthenticated encryption method must not be accepted.");

        Console.WriteLine("File encryption regression tests: PASS");
    }

    private static void ExpectCryptographicFailure(Action action, string message)
    {
        try { action(); }
        catch (System.Security.Cryptography.CryptographicException) { return; }
        throw new InvalidOperationException(message);
    }
}
