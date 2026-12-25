// Fetch transport runtime test: synchronous GET and HEAD against an isolated local file.
use /deal/web;
use /deal/data/file;
use /deal/data/temporary;

{
    const _test_name = local.name(".");
    log.subject(`${_test_name} RUNTIME TEST STARTED!`);

    const file = new File by Temporary.path("DEAL-Runtime-Fetch-" + Date.now() + ".txt", "utf8");
    const payload = "DEAL local Fetch transport";
    try {
        file.write(payload);

        const response = fetch(file.path);
        if (!response.ok || response.status !== 200)
            throw new Error("Synchronous Fetch did not return a successful local-file response.");

        if (response.text() !== payload)
            throw new Error("Synchronous Fetch did not return the local-file response body.");

        const head = fetch(file.path, { method: "HEAD" });
        if (!head.ok || head.status !== 200 || head.text() !== "")
            throw new Error("HEAD Fetch did not return a successful bodyless response.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    } finally {
        file.delete();
    }
}
