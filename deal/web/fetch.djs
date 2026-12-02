use deal/core;
use deal/make/logical;

command fetched = false;

// Fetch adapts the Web Fetch API objects to the native Transfer transport.
// Request and Response behavior stays in JavaScript; Transfer handles only I/O.

function getTransport() {
    const transport = typeof application !== "undefined" && application.Engine && application.Engine.Transfer;
    if (!transport) throw new Error("The DEAL Transfer host is not available.");
    if (!transport.IsAlive) transport.Initial();
    return transport;
}

async command #Fetch:start(input, init) {
    fetched = false;
    const source = input instanceof Request ? input : null;
    const request = new Request(input, init);

    if (source && source._hasBody)
        source.bodyUsed = true;

    if (request.signal && request.signal.aborted)
        throw request.signal.reason || abortError();

    if (request.redirect !== "follow")
        throw new TypeError("The host transport currently supports redirect:'follow' only.");
    if (request.mode === "no-cors")
        throw new TypeError("Opaque no-cors responses are not implemented by the host transport.");
    if (request.cache === "force-cache" || request.cache === "only-if-cached")
        throw new TypeError("The host transport does not implement browser cache lookup modes.");
    if (request.integrity)
        throw new TypeError("Subresource integrity is not available in the host transport.");

    let transport, id, abortListener;
    try {
        transport = getTransport();
        id = "fetch-" + Date.now() + "-" + Math.random().toString(36).slice(2);

        if (request.signal) {
            abortListener = () => transport.Abort(id);
            request.signal.addEventListener("abort", abortListener, { once: true });
        }

        const requestJson = JSON.stringify({
            Method: request.method,
            Url: request.url,
            BaseAddress: typeof location !== "undefined" ? location.href : null,
            Timeout: request.timeout,
            Headers: Object.fromEntries(request.headers.entries()),
            Id: id,
            BodyBase64: request._hasBody ? Make.base64FromBytes(request._bytes) : null,
            Credentials: request.credentials,
            Mode: request.mode
        });

        // Await the CLR Task directly. ClearScript's Task/Promise conversion
        // exposes it as a JavaScript awaitable; Promise.resolve(Task) is not
        // needed and can expose CLR Task members in some host configurations.
        const responseJson = await transport.FetchRequestJsonAsync(requestJson);

        if (request.signal && request.signal.aborted)
            throw request.signal.reason || abortError();

        const result = JSON.parse(String(responseJson));
        const noBody = request.method === "HEAD" || [204, 205, 304].includes(Number(result.status));
        const body = noBody ? null : Make.bytesFromBase64(result.data || "");
        const response = new Response(body, result);
        fetched = true;
        return response;
    } catch (error) {
        fetched = false;
        if (request.signal && request.signal.aborted)
            throw request.signal.reason || abortError();

        const hostErrorName = error && (
            error.name ||
            (error.GetType && error.GetType().Name) ||
            (error.hostException && error.hostException.GetType && error.hostException.GetType().Name)
        );
        if (request.timeout > 0 && (
            hostErrorName === "TimeoutException" ||
            hostErrorName === "TaskCanceledException" ||
            /task.*cancel|canceled|cancelled/i.test(String(error && error.message || ""))
        )) throw timeoutError();

        throw error;
    } finally {
        if (abortListener)
            request.signal.removeEventListener("abort", abortListener);
    }
}

command Fetch.isDealFetch = true;
