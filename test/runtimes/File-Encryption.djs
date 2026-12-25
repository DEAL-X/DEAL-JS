// Encryption runtime test: File encryption/decryption through the ClearScript host cryptography provider.
// Requires ExtendedHostFunctions exposed as the global 'host' value.
use /deal/data/file;
use /deal/data/temporary;

{
    const _test_name = local.name(".");
    log.subject(`${_test_name} RUNTIME TEST STARTED!`);

    const file = new File by Temporary.path("DEAL-Runtime-Encryption-" + Date.now() + ".txt", "utf8");
    const plainText = "DEAL runtime encryption check";

    try {
        file.write(plainText);
        file.encrypt();

        const encrypted = file.read();
        if (encrypted == null || encrypted === "" || encrypted === plainText)
            throw new Error("File.encrypt did not replace the plaintext with ciphertext.");

        if (file.decryptRead() !== plainText)
            throw new Error("File.decryptRead did not recover the original plaintext.");

        file.decrypt();
        if (file.read() !== plainText)
            throw new Error("File.decrypt did not restore the original file content.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    } finally {
        file.delete();
    }
}
