use deal/core;
use deal/make/logical;

function getTransport() {
    const transport = typeof application !== "undefined" && application.Engine && application.Engine.Transfer;
    if (!transport) throw new Error("The DEAL Transfer host is not available.");
    if (!transport.IsAlive) transport.Initial();
    return transport;
}

function prepareFetch(input, init) {
    application.Engine.Transfer.Fetched = false;
    const source = input instanceof Request ? input : null;
    const request = new Request(input, init);
    if (source && source._hasBody) source.bodyUsed = true;
    if (request.signal && request.signal.aborted) throw request.signal.reason || abortError();
    if (request.redirect !== "follow") throw new TypeError("The host transport currently supports redirect:'follow' only.");
    if (request.mode === "no-cors") throw new TypeError("Opaque no-cors responses are not implemented by the host transport.");
    if (request.cache === "force-cache" || request.cache === "only-if-cached")
        throw new TypeError("The host transport does not implement browser cache lookup modes.");
    if (request.integrity) throw new TypeError("Subresource integrity is not available in the host transport.");

    const transport = getTransport();
    const id = "fetch-" + Date.now() + "-" + Math.random().toString(36).slice(2);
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
    let abortListener = null;
    if (request.signal) {
        abortListener = () => transport.Abort(id);
        request.signal.addEventListener("abort", abortListener, { once: true });
    }
    return { request, transport, requestJson, abortListener };
}

function completeFetch(context, responseJson) {
    const request = context.request;
    if (request.signal && request.signal.aborted) throw request.signal.reason || abortError();
    const result = JSON.parse(String(responseJson));
    const noBody = request.method === "HEAD" || [204, 205, 304].includes(Number(result.status));
    const body = noBody ? null : Make.bytesFromBase64(result.data || "");
    const response = new Response(body, result);
    application.Engine.Transfer.Fetched = true;
    return response;
}

function throwFetchError(context, error) {
    application.Engine.Transfer.Fetched = false;
    if (!context) throw error;
    const request = context.request;
    if (request.signal && request.signal.aborted) throw request.signal.reason || abortError();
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
}

function releaseFetch(context) {
    if (context && context.abortListener)
        context.request.signal.removeEventListener("abort", context.abortListener);
}

command #fetch:start(input, init) {
    let context = null;
    try {
        context = prepareFetch(input, init);
        return completeFetch(context, context.transport.FetchRequestJson(context.requestJson));
    } catch (error) {
        return throwFetchError(context, error);
    } finally {
        releaseFetch(context);
    }
}

async command #fetchAsync:start(input, init) {
    let context = null;
    try {
        context = prepareFetch(input, init);
        const responseJson = await context.transport.FetchRequestJsonAsync(context.requestJson);
        return completeFetch(context, responseJson);
    } catch (error) {
        return throwFetchError(context, error);
    } finally {
        releaseFetch(context);
    }
}