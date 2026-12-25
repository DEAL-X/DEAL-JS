// Legacy Send runtime test: deterministic request shaping without making a network request.
use /deal/core;
use /deal/web/send.js;

{
    const _test_name = local.name(".");
    log.subject(`${_test_name} RUNTIME TEST STARTED!`);

    try {
        const getRequest = Send._prepare("GET", "https://example.test/search", { q: "Ada Lovelace" });
        if (getRequest.method !== "GET" ||
            getRequest.url !== "https://example.test/search?q=Ada%20Lovelace" ||
            getRequest.data !== null || getRequest.contentType !== null)
            throw new Error("Send GET query serialization failed.");

        const postRequest = Send._prepare("POST", "https://example.test/items", { name: "Ada" });
        if (postRequest.method !== "POST" ||
            postRequest.contentType !== "application/json; charset=utf-8" ||
            postRequest.data !== '{"name":"Ada"}')
            throw new Error("Send JSON request-body preparation failed.");

        const customRequest = Send._prepare("PURGE", "https://example.test/items/1", { id: 1 });
        const customBody = JSON.parse(customRequest.data);
        if (customRequest.method !== "POST" || customBody.__METHOD !== "PURGE" || customBody.id !== 1)
            throw new Error("Send custom-method tunneling failed.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    }
}
