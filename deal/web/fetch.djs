// DEAL Fetch compatibility layer for the ClearScript host.
// Transfer owns URL resolution, HTTP/file transport, request validation,
// response metadata, and byte encoding. This module only adapts the Web API
// Request and Response objects to the native host bridge.

function getTransport() {
    const transport = typeof application !== "undefined" && application.Engine && application.Engine.Transfer;
    if (!transport) throw new Error("The DEAL Transfer host is not available.");
    if (!transport.IsAlive) transport.Initial();
    return transport;
}

async command #Fetch:start(input, init) {
    let request;
    try {
        request = input instanceof Request && init === undefined
            ? input.clone()
            : new Request(input, init);
    } catch (error) {
        return Promise.reject(error);
    }

    if (request.signal && request.signal.aborted)
        return Promise.reject(abortError());

    // These options require browser security or lifecycle services that
    // ClearScript does not provide. Reject them rather than silently ignoring.
    if (request.redirect !== "follow")
        return Promise.reject(new TypeError("The host transport supports redirect:'follow' only."));
    if (request.mode !== "cors")
        return Promise.reject(new TypeError("The host transport supports mode:'cors' only; browser CORS is not emulated."));
    if (request.cache !== "default")
        return Promise.reject(new TypeError("Browser cache modes are not implemented by the host transport."));
    if (request.integrity)
        return Promise.reject(new TypeError("Subresource integrity is not implemented by the host transport."));
    if (request.referrer)
        return Promise.reject(new TypeError("Browser referrer policy is not implemented by the host transport."));
    if (request.keepalive)
        return Promise.reject(new TypeError("Browser keepalive semantics are not implemented by the host transport."));

    let transport, id, abortListener, operation;
    try {
        transport = getTransport();
        id = "fetch-" + Date.now() + "-" + Math.random().toString(36).slice(2);

        if (request.signal && typeof request.signal.addEventListener === "function") {
            abortListener = () => transport.Abort(id);
            request.signal.addEventListener("abort", abortListener, { once: true });
        }

        // The C# TransferRequest is the single boundary between DEAL's Fetch
        // objects and the host transport. URL normalization happens in C#.
        operation = transport.FetchRequestJsonAsync(JSON.stringify({
            Method: request.method,
            Url: request.url,
            BaseAddress: typeof location !== "undefined" ? location.href : null,
            Timeout: request.timeout,
            Headers: Object.fromEntries(request.headers.entries()),
            Id: id,
            BodyBase64: request._bytes.length
                ? Make.base64FromBytes(request._bytes)
                : null,
            Credentials: request.credentials
        }));
    } catch (error) {
        if (abortListener) request.signal.removeEventListener("abort", abortListener);
        return Promise.reject(error);
    }

    return Promise.resolve(operation).then(json => {
        if (request.signal && request.signal.aborted) throw abortError();

        // Transfer always returns response bytes as Base64. This avoids
        // treating arbitrary text (HTML, JSON, etc.) as encoded binary data.
        const result = JSON.parse(String(json));
        const body = Make.bytesFromBase64(result.data || "");
        return new Response(body, result);
    }).catch(error => {
        if (request.signal && request.signal.aborted) throw abortError();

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
    }).finally(() => {
        if (abortListener) request.signal.removeEventListener("abort", abortListener);
    });
}

command Fetch.isDealFetch = true;
