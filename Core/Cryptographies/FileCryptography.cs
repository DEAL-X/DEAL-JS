using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace MiMFa.Core.Cryptographies
{
    /// <summary>
    /// Authenticated file encryption for DEAL data files. Uses AES-256-CBC with
    /// encrypt-then-MAC (HMAC-SHA256) and PBKDF2-SHA256 key derivation.
    /// </summary>
    public static class FileCryptograph
    {
        public const string DefaultMethod = "AES-256-CBC-HMAC-SHA256";
        private const string EnvelopePrefix = "DEAL-FC:";
        private const int SaltSize = 16;
        private const int IvSize = 16;
        private const int MacSize = 32;
        private const int DerivedKeySize = 64;
        private const int DefaultIterations = 210000;
        private const int MinimumIterations = 100000;
        private const int MaximumIterations = 1000000;
        private static readonly object KeyLock = new object();

        /// <summary>Returns the per-user Agent settings path, named after the OS user.</summary>
        public static string GetUserSettingsPath(string product)
        {
            var directory = GetUserDataDirectory(product);
            return Path.Combine(directory, SafeFileName(Environment.UserName) + ".json");
        }

        /// <summary>
        /// Gets a per-user encryption secret. Windows stores a random key protected
        /// with DPAPI CurrentUser. Other platforms require DEAL_AGENT_CONFIG_KEY
        /// to be supplied by the host environment.
        /// </summary>
        public static string GetOrCreateUserKey(string product)
        {
            var environmentKey = Environment.GetEnvironmentVariable("DEAL_AGENT_CONFIG_KEY");
            if (!string.IsNullOrWhiteSpace(environmentKey))
            {
                if (environmentKey.Length < 32)
                    throw new CryptographicException("DEAL_AGENT_CONFIG_KEY must contain at least 32 characters.");
                return environmentKey;
            }

            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                throw new PlatformNotSupportedException(
                    "Automatic per-user key protection currently uses Windows DPAPI. Set DEAL_AGENT_CONFIG_KEY to a private random secret on this platform.");

            lock (KeyLock)
            {
                var directory = GetUserDataDirectory(product);
                var keyPath = Path.Combine(directory, ".master-key");
                var entropy = GetEntropy(product);

                if (File.Exists(keyPath))
                {
                    var protectedKey = File.ReadAllBytes(keyPath);
                    var key = ProtectedData.Unprotect(protectedKey, entropy, DataProtectionScope.CurrentUser);
                    if (key.Length != 32)
                        throw new CryptographicException("The protected DEAL master key has an invalid length.");
                    return Convert.ToBase64String(key);
                }

                var rawKey = new byte[32];
                using (var random = RandomNumberGenerator.Create())
                    random.GetBytes(rawKey);

                var encryptedKey = ProtectedData.Protect(rawKey, entropy, DataProtectionScope.CurrentUser);
                var temporaryPath = keyPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                File.WriteAllBytes(temporaryPath, encryptedKey);
                try
                {
                    File.Move(temporaryPath, keyPath);
                }
                catch
                {
                    if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
                    if (!File.Exists(keyPath)) throw;
                    var existing = ProtectedData.Unprotect(File.ReadAllBytes(keyPath), entropy, DataProtectionScope.CurrentUser);
                    if (existing.Length != 32) throw new CryptographicException("The protected DEAL master key has an invalid length.");
                    return Convert.ToBase64String(existing);
                }
                return Convert.ToBase64String(rawKey);
            }
        }

        /// <summary>Encrypts text into a versioned, authenticated DEAL file envelope.</summary>
        public static string Encrypt(string plaintext, string key, string method)
        {
            ValidateMethod(method);
            ValidateKey(key);
            plaintext = plaintext ?? string.Empty;

            var salt = RandomBytes(SaltSize);
            var iv = RandomBytes(IvSize);
            var cipherBytes = new byte[0];
            byte[] encryptionKey;
            byte[] authenticationKey;
            DeriveKeys(key, salt, DefaultIterations, out encryptionKey, out authenticationKey);

            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.BlockSize = 128;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = encryptionKey;
                aes.IV = iv;
                using (var encryptor = aes.CreateEncryptor())
                {
                    var clearBytes = Encoding.UTF8.GetBytes(plaintext);
                    cipherBytes = encryptor.TransformFinalBlock(clearBytes, 0, clearBytes.Length);
                    Array.Clear(clearBytes, 0, clearBytes.Length);
                }
            }

            var iterationBytes = Int32ToBigEndian(DefaultIterations);
            var authenticated = BuildAuthenticatedData(method, salt, iv, iterationBytes, cipherBytes);
            byte[] tag;
            using (var hmac = new HMACSHA256(authenticationKey))
                tag = hmac.ComputeHash(authenticated);

            var payload = new byte[SaltSize + IvSize + 4 + MacSize + cipherBytes.Length];
            var offset = 0;
            Buffer.BlockCopy(salt, 0, payload, offset, SaltSize); offset += SaltSize;
            Buffer.BlockCopy(iv, 0, payload, offset, IvSize); offset += IvSize;
            Buffer.BlockCopy(iterationBytes, 0, payload, offset, 4); offset += 4;
            Buffer.BlockCopy(tag, 0, payload, offset, MacSize); offset += MacSize;
            Buffer.BlockCopy(cipherBytes, 0, payload, offset, cipherBytes.Length);

            Array.Clear(encryptionKey, 0, encryptionKey.Length);
            Array.Clear(authenticationKey, 0, authenticationKey.Length);
            return EnvelopePrefix + Convert.ToBase64String(payload);
        }

        /// <summary>Authenticates and decrypts a DEAL file envelope.</summary>
        public static string Decrypt(string envelope, string key, string method)
        {
            ValidateMethod(method);
            ValidateKey(key);
            if (string.IsNullOrWhiteSpace(envelope) || !envelope.StartsWith(EnvelopePrefix, StringComparison.Ordinal))
                throw new CryptographicException("The file is not a supported encrypted DEAL file.");

            byte[] payload;
            try { payload = Convert.FromBase64String(envelope.Substring(EnvelopePrefix.Length)); }
            catch (FormatException error) { throw new CryptographicException("The encrypted DEAL file is malformed.", error); }

            if (payload.Length < SaltSize + IvSize + 4 + MacSize + 16)
                throw new CryptographicException("The encrypted DEAL file is truncated.");

            var offset = 0;
            var salt = Slice(payload, offset, SaltSize); offset += SaltSize;
            var iv = Slice(payload, offset, IvSize); offset += IvSize;
            var iterationBytes = Slice(payload, offset, 4); offset += 4;
            var iterations = BigEndianToInt32(iterationBytes);
            if (iterations < MinimumIterations || iterations > MaximumIterations)
                throw new CryptographicException("The encrypted DEAL file uses an unsupported key-derivation work factor.");

            var suppliedTag = Slice(payload, offset, MacSize); offset += MacSize;
            var cipherBytes = Slice(payload, offset, payload.Length - offset);
            if (cipherBytes.Length == 0 || cipherBytes.Length % 16 != 0)
                throw new CryptographicException("The encrypted DEAL file has an invalid ciphertext length.");

            byte[] encryptionKey;
            byte[] authenticationKey;
            DeriveKeys(key, salt, iterations, out encryptionKey, out authenticationKey);
            var authenticated = BuildAuthenticatedData(method, salt, iv, iterationBytes, cipherBytes);
            byte[] expectedTag;
            using (var hmac = new HMACSHA256(authenticationKey))
                expectedTag = hmac.ComputeHash(authenticated);

            if (!FixedTimeEquals(suppliedTag, expectedTag))
            {
                Array.Clear(encryptionKey, 0, encryptionKey.Length);
                Array.Clear(authenticationKey, 0, authenticationKey.Length);
                throw new CryptographicException("The encrypted DEAL file failed authentication. The key or contents may be incorrect.");
            }

            try
            {
                using (var aes = Aes.Create())
                {
                    aes.KeySize = 256;
                    aes.BlockSize = 128;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    aes.Key = encryptionKey;
                    aes.IV = iv;
                    using (var decryptor = aes.CreateDecryptor())
                    {
                        var clearBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
                        try { return Encoding.UTF8.GetString(clearBytes); }
                        finally { Array.Clear(clearBytes, 0, clearBytes.Length); }
                    }
                }
            }
            finally
            {
                Array.Clear(encryptionKey, 0, encryptionKey.Length);
                Array.Clear(authenticationKey, 0, authenticationKey.Length);
            }
        }

        private static void ValidateMethod(string method)
        {
            if (!string.Equals(method, DefaultMethod, StringComparison.Ordinal))
                throw new CryptographicException("Unsupported DEAL file encryption method: " + (method ?? "(null)"));
        }

        private static void ValidateKey(string key)
        {
            if (string.IsNullOrEmpty(key))
                throw new CryptographicException("Set File.key before using encrypted file operations.");
        }

        private static void DeriveKeys(string password, byte[] salt, int iterations,
            out byte[] encryptionKey, out byte[] authenticationKey)
        {
            var material = Pbkdf2Sha256(password, salt, iterations, DerivedKeySize);
            encryptionKey = Slice(material, 0, 32);
            authenticationKey = Slice(material, 32, 32);
            Array.Clear(material, 0, material.Length);
        }

        // PBKDF2-HMAC-SHA256 implemented directly because netstandard2.0
        // does not expose the HashAlgorithmName Rfc2898DeriveBytes overload.
        private static byte[] Pbkdf2Sha256(string password, byte[] salt, int iterations, int outputLength)
        {
            var passwordBytes = Encoding.UTF8.GetBytes(password);
            var output = new byte[outputLength];
            try
            {
                using (var hmac = new HMACSHA256(passwordBytes))
                {
                    var blockCount = (outputLength + 31) / 32;
                    var outputOffset = 0;
                    for (var block = 1; block <= blockCount; block++)
                    {
                        var blockInput = new byte[salt.Length + 4];
                        Buffer.BlockCopy(salt, 0, blockInput, 0, salt.Length);
                        blockInput[salt.Length] = (byte)(block >> 24);
                        blockInput[salt.Length + 1] = (byte)(block >> 16);
                        blockInput[salt.Length + 2] = (byte)(block >> 8);
                        blockInput[salt.Length + 3] = (byte)block;

                        var u = hmac.ComputeHash(blockInput);
                        var aggregate = (byte[])u.Clone();
                        Array.Clear(blockInput, 0, blockInput.Length);

                        for (var iteration = 1; iteration < iterations; iteration++)
                        {
                            var next = hmac.ComputeHash(u);
                            Array.Clear(u, 0, u.Length);
                            u = next;
                            for (var index = 0; index < aggregate.Length; index++)
                                aggregate[index] ^= u[index];
                        }

                        var count = Math.Min(aggregate.Length, outputLength - outputOffset);
                        Buffer.BlockCopy(aggregate, 0, output, outputOffset, count);
                        outputOffset += count;
                        Array.Clear(u, 0, u.Length);
                        Array.Clear(aggregate, 0, aggregate.Length);
                    }
                }
                return output;
            }
            catch
            {
                Array.Clear(output, 0, output.Length);
                throw;
            }
            finally
            {
                Array.Clear(passwordBytes, 0, passwordBytes.Length);
            }
        }

        private static byte[] BuildAuthenticatedData(string method, byte[] salt, byte[] iv,
            byte[] iterations, byte[] ciphertext)
        {
            var prefix = Encoding.UTF8.GetBytes(EnvelopePrefix + method + "|");
            var data = new byte[prefix.Length + salt.Length + iv.Length + iterations.Length + ciphertext.Length];
            var offset = 0;
            Buffer.BlockCopy(prefix, 0, data, offset, prefix.Length); offset += prefix.Length;
            Buffer.BlockCopy(salt, 0, data, offset, salt.Length); offset += salt.Length;
            Buffer.BlockCopy(iv, 0, data, offset, iv.Length); offset += iv.Length;
            Buffer.BlockCopy(iterations, 0, data, offset, iterations.Length); offset += iterations.Length;
            Buffer.BlockCopy(ciphertext, 0, data, offset, ciphertext.Length);
            return data;
        }

        private static byte[] RandomBytes(int length)
        {
            var bytes = new byte[length];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
            return bytes;
        }

        private static byte[] Slice(byte[] source, int offset, int length)
        {
            var result = new byte[length];
            Buffer.BlockCopy(source, offset, result, 0, length);
            return result;
        }

        private static bool FixedTimeEquals(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length) return false;
            var difference = 0;
            for (var index = 0; index < left.Length; index++)
                difference |= left[index] ^ right[index];
            return difference == 0;
        }

        private static byte[] Int32ToBigEndian(int value)
        {
            return new[] {
                (byte)(value >> 24), (byte)(value >> 16),
                (byte)(value >> 8), (byte)value
            };
        }

        private static int BigEndianToInt32(byte[] value)
        {
            return (value[0] << 24) | (value[1] << 16) | (value[2] << 8) | value[3];
        }

        private static byte[] GetEntropy(string product)
        {
            return Encoding.UTF8.GetBytes("MiMFa.DEAL.FileCryptography.v1|" +
                (product ?? string.Empty) + "|" + Environment.UserName);
        }

        private static string GetUserDataDirectory(string product)
        {
            var root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(root))
                root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root))
                throw new InvalidOperationException("The OS did not provide a per-user application data directory.");

            var directory = Path.Combine(root, "MiMFa", "DEAL", SafeFileName(product));
            Directory.CreateDirectory(directory);
            return directory;
        }

        private static string SafeFileName(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "default";
            var invalid = Path.GetInvalidFileNameChars();
            var builder = new StringBuilder(value.Length);
            foreach (var character in value)
                builder.Append(Array.IndexOf(invalid, character) >= 0 || character == '/' || character == '\\' ? '_' : character);
            return builder.ToString();
        }
    }
}
