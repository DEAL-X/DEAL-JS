// Fetch runtime test: Request, Response, Headers, body consumption, bytes, and cancellation primitives.
use /deal/web;

{
    const _test_name = local.name(".");
    log.subject(`${_test_name} RUNTIME TEST STARTED!`);

    try {
        const headers = new Headers({
            "Content-Type": "application/json",
            "X-DEAL-Test": "runtime"
        });
        if (headers.get("content-type") !== "application/json" || !headers.has("x-deal-test"))
            throw new Error("Fetch Headers normalization or lookup failed.");

        const request = new Request("https://example.test/data", {
            method: "POST",
            headers: headers,
            body: JSON.stringify({ value: 7 }),
            timeout: 5000
        });
        if (request.method !== "POST" || request.url !== "https://example.test/data" ||
            request.headers.get("x-deal-test") !== "runtime" || request.timeout !== 5000)
            throw new Error("Request initialization failed.");

        if (request.text() !== '{"value":7}' || !request.bodyUsed)
            throw new Error("Request body reading or bodyUsed tracking failed.");

        const response = Response.json({ value: 7 }, {
            status: 201,
            headers: { "X-DEAL-Response": "created" }
        });
        if (response.status !== 201 || !response.ok ||
            response.headers.get("x-deal-response") !== "created")
            throw new Error("Response status or headers failed.");

        const result = response.json();
        if (result.value !== 7 || !response.bodyUsed)
            throw new Error("Response JSON parsing or bodyUsed tracking failed.");

        let rejectedReuse = false;
        try {
            response.text();
        } catch (error) {
            rejectedReuse = true;
        }
        if (!rejectedReuse)
            throw new Error("A consumed response body was allowed to be read again.");

        const binary = new Response(Make.uint8Array("DEAL"));
        if (binary.text() !== "DEAL")
            throw new Error("Response byte-body decoding failed.");

        const controller = new AbortController();
        let abortNotified = false;
        controller.signal.addEventListener("abort", () => { abortNotified = true; });
        controller.abort();
        if (!controller.signal.aborted || !abortNotified)
            throw new Error("AbortController did not notify its signal listeners.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    }
}
