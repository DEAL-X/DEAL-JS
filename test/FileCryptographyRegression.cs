using System;
using System.IO;
using MiMFa.Core.Cryptographies;

internal static class FileCryptographRegression
{
    public static void Run()
    {
        const string secret = "test-only-deal-file-key-material-2026";
        const string original = "{\"model\":\"gpt-4.1-mini\",\"system\":\"hello\"}";

        var encrypted = FileCryptograph.Encrypt(original, secret, FileCryptograph.DefaultMethod);
        if (!encrypted.StartsWith("DEAL-FC:", StringComparison.Ordinal))
            throw new InvalidOperationException("Encrypted file envelope version marker is missing.");

        var decrypted = FileCryptograph.Decrypt(encrypted, secret, FileCryptograph.DefaultMethod);
        if (!string.Equals(original, decrypted, StringComparison.Ordinal))
            throw new InvalidOperationException("Encrypted file round-trip did not preserve the original text.");

        ExpectCryptographicFailure(
            () => FileCryptograph.Decrypt(encrypted, "a-different-secret-key-material", FileCryptograph.DefaultMethod),
            "Decrypting with a different key should fail.");

        var payload = Convert.FromBase64String(encrypted.Substring("DEAL-FC:".Length));
        payload[payload.Length - 1] ^= 0x01;
        var tampered = "DEAL-FC:" + Convert.ToBase64String(payload);
        ExpectCryptographicFailure(
            () => FileCryptograph.Decrypt(tampered, secret, FileCryptograph.DefaultMethod),
            "Decrypting tampered ciphertext should fail.");

        ExpectCryptographicFailure(
            () => FileCryptograph.Encrypt(original, secret, "AES-256-CBC"),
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
