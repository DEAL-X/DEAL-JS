# Encrypted DEAL File storage

The `File` object keeps its existing plaintext `read()` and `write()` behavior for compatibility. Encrypted storage is explicit:

- `key`: secret used for key derivation; it is never embedded in the encrypted file.
- `method`: currently `AES-256-CBC-HMAC-SHA256`.
- `encrypt(value)` / `decrypt(envelope)`: convert text to and from an authenticated envelope.
- `writeEncrypted(value)` / `readEncrypted()`: write and read encrypted text.

Example in the ClearScript DEAL Console:

```deal
use deal/data/file;

const cryptography = host.type("MiMFa.Engine.DEAL.JS.FileCryptography");
const settings = File(cryptography.GetUserSettingsPath("Agent"));
settings.key = cryptography.GetOrCreateUserKey("Agent");
settings.method = cryptography.DefaultMethod;

settings.writeEncrypted(JSON.stringify({
    model: "gpt-4.1-mini",
    endpoint: "",
    system: "You are a helpful assistant."
}, null, 2));

const restored = JSON.parse(settings.readEncrypted());
```

## Format and key protection

The envelope is versioned (`DEALENC1:`) and contains a fresh random salt and IV. The content is encrypted with AES-256-CBC and authenticated with HMAC-SHA256 (encrypt-then-MAC). A PBKDF2-SHA256 derivation (210,000 iterations) separates encryption and authentication keys. Authentication is verified before decryption.

On Windows, `GetOrCreateUserKey("Agent")` generates a random master key and stores only its DPAPI CurrentUser-protected form in the per-user application data directory. The JSON file name is the current OS username plus `.json`. The key is not stored in that JSON file.

On non-Windows systems, set `DEAL_AGENT_CONFIG_KEY` to a private random secret (at least 32 characters) in the host environment. Do not commit that secret or put it in the settings JSON.

Encrypted methods require ClearScript `ExtendedHostFunctions` to be exposed as the global `host` object. Existing plaintext file operations remain unchanged.
