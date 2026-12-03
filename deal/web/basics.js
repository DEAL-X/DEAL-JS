function bindInstanceMethods(instance) {
    for (let prototype = Object.getPrototypeOf(instance);
        prototype && prototype !== Object.prototype;
        prototype = Object.getPrototypeOf(prototype)) {
        for (const key of Reflect.ownKeys(prototype)) {
            if (key === "constructor" || Object.prototype.hasOwnProperty.call(instance, key))
                continue;
            const descriptor = Object.getOwnPropertyDescriptor(prototype, key);
            if (descriptor && typeof descriptor.value === "function")
                Object.defineProperty(instance, key, {
                    configurable: true,
                    writable: true,
                    value: descriptor.value.bind(instance)
                });
        }
    }
    return instance;
}

function createError(name, message) {
    const error = new Error(message);
    error.name = name;
    return error;
}
function abortError() { return createError("AbortError", "The operation was aborted."); }
function timeoutError() { return createError("TimeoutError", "The request timed out."); }

// ClearScript does not provide AbortController by default. Supply the small
// EventTarget subset required by Request.signal and Transfer.Abort().
class DealAbortSignal {
    constructor() {
        this.aborted = false;
        this.reason = undefined;
        this.onabort = null;
        this._listeners = new Set();
        bindInstanceMethods(this);
    }
    addEventListener(type, callback) {
        if (type === "abort" && typeof callback === "function") this._listeners.add(callback);
    }
    removeEventListener(type, callback) {
        if (type === "abort") this._listeners.delete(callback);
    }
    throwIfAborted() {
        if (this.aborted) throw this.reason || abortError();
    }
    _abort(reason) {
        if (this.aborted) return;
        this.aborted = true;
        this.reason = reason || abortError();
        const event = { type: "abort", target: this };
        this._listeners.forEach(callback => {
            try { callback.call(this, event); } catch (error) { console.error(error); }
        });
        this._listeners.clear();
        if (typeof this.onabort === "function") {
            try { this.onabort.call(this, event); } catch (error) { console.error(error); }
        }
    }
}
class DealAbortController {
    constructor() { this.signal = new DealAbortSignal(); bindInstanceMethods(this); }
    abort(reason) { this.signal._abort(reason); }
}
// ------------------------------------------------------------
// Headers
// ------------------------------------------------------------
class Headers {
    constructor(init) {
        this._items = new Map();
        if (init instanceof Headers) init.forEach((v, k) => this.append(k, v));
        else if (Array.isArray(init)) init.forEach(pair => {
            if (!Array.isArray(pair) || pair.length !== 2) throw new TypeError("Each header pair must contain a name and value.");
            this.append(pair[0], pair[1]);
        });
        else if (init && typeof init.forEach === "function") init.forEach((v, k) => this.append(k, v));
        else if (init && typeof init === "object") Object.keys(init).forEach(k => this.append(k, init[k]));
        else if (init != null) throw new TypeError("Invalid Headers initializer.");
        bindInstanceMethods(this);
    }
    _name(name) {
        const key = String(name);
        if (!/^[!#$%&'*+.^_`|~0-9A-Za-z-]+$/.test(key)) throw new TypeError("Invalid header name: " + key);
        return key.toLowerCase();
    }
    _value(value) {
        const raw = String(value);
        if (/[\r\n]/.test(raw)) throw new TypeError("Invalid header value.");
        return raw.replace(/^[\t ]+|[\t ]+$/g, "");
    }
    append(name, value) {
        const key = this._name(name), val = this._value(value);
        this._items.set(key, this._items.has(key) ? this._items.get(key) + ", " + val : val);
    }
    set(name, value) { this._items.set(this._name(name), this._value(value)); }
    get(name) { return this._items.get(this._name(name)) ?? null; }
    has(name) { return this._items.has(this._name(name)); }
    delete(name) { this._items.delete(this._name(name)); }
    forEach(callback, thisArg) {
        if (typeof callback !== "function") throw new TypeError("Headers.forEach callback must be a function.");
        this._items.forEach((v, k) => callback.call(thisArg, v, k, this));
    }
    *entries() { yield* this._items.entries(); }
    *keys() { yield* this._items.keys(); }
    *values() { yield* this._items.values(); }
    [Symbol.iterator]() { return this.entries(); }
}

// ------------------------------------------------------------
// Body and Blob fallback
// ------------------------------------------------------------
class DealBlob {
    constructor(parts = [], options = {}) {
        const chunks = parts.map(part => {
            if (part instanceof DealBlob) return part._bytes;
            if (typeof Blob !== "undefined" && part instanceof Blob) return null;
            return Make.uint8Array(part);
        });
        if (chunks.some(chunk => chunk === null))
            throw new TypeError("Native Blob parts cannot be mixed in this host fallback.");
        const size = chunks.reduce((sum, chunk) => sum + chunk.length, 0);
        this._bytes = new Uint8Array(size);
        let offset = 0;
        chunks.forEach(chunk => { this._bytes.set(chunk, offset); offset += chunk.length; });
        this.size = size;
        this.type = String(options.type || "").toLowerCase();
        bindInstanceMethods(this);
    }
    arrayBuffer() { return Promise.resolve(this._bytes.slice().buffer); }
    text() { return Promise.resolve(Make.textFromBytes(this._bytes)); }
    slice(index = 0, count = this.size, type = "") {
        const fromIndex = index < 0 ? Math.max(this.size + index, 0) : Math.min(index, this.size);
        const toIndex = count < 0 ? Math.max(this.size + count, 0) : Math.min(count, this.size);
        return new DealBlob([this._bytes.slice(fromIndex, Math.max(fromIndex, toIndex))], { type });
    }
}
const BlobType = typeof Blob !== "undefined" ? Blob : DealBlob;

class Body {
    constructor(bytes, bodyUsed = false, hasBody = true) {
        this._bytes = Make.uint8Array(bytes);
        this.bodyUsed = !!bodyUsed;
        this._hasBody = !!hasBody;
        bindInstanceMethods(this);
    }
    _consume() {
        if (!this._hasBody) return Promise.resolve(this._bytes);
        if (this.bodyUsed) return Promise.reject(new TypeError("Body has already been consumed."));
        this.bodyUsed = true;
        return Promise.resolve(this._bytes);
    }
    arrayBuffer() {
        return this._consume().then(bytes => bytes.buffer.slice(bytes.byteOffset, bytes.byteOffset + bytes.byteLength));
    }
    text() { return this._consume().then(Make.textFromBytes); }
    json() { return this.text().then(text => JSON.parse(text)); }
    blob() { return this._consume().then(bytes => new BlobType([bytes], { type: this.headers?.get("content-type") || "" })); }
    formData() {
        return this.text().then(text => {
            const contentType = this.headers?.get("content-type") || "";
            if (!/^application\/x-www-form-urlencoded(?:\s*;|$)/i.test(contentType))
                throw new TypeError("formData() currently supports application/x-www-form-urlencoded bodies only.");
            if (typeof URLSearchParams === "undefined" || typeof FormData === "undefined")
                throw new TypeError("URLSearchParams and FormData are not available in this runtime.");
            const data = new FormData();
            for (const [key, value] of new URLSearchParams(text)) data.append(key, value);
            return data;
        });
    }
}

// ------------------------------------------------------------
// Request
// ------------------------------------------------------------
class Request extends Body {
    constructor(input, init = {}) {
        init = init == null ? {} : init;
        if (input instanceof Request && input.bodyUsed)
            throw new TypeError("Cannot construct a Request from a body that has already been consumed.");
        const source = input instanceof Request ? input : null;
        const hasBody = Object.prototype.hasOwnProperty.call(init, "body");
        const bodyValue = hasBody ? init.body : source ? source._bytes : null;
        const bodyPresent = hasBody
            ? bodyValue !== null && bodyValue !== undefined
            : source ? source._hasBody : false;
        const headers = new Headers(init.headers !== undefined ? init.headers : source && source.headers);
        let body;
        if (typeof URLSearchParams !== "undefined" && bodyValue instanceof URLSearchParams) {
            body = Make.uint8Array(bodyValue.toString());
            if (!headers.has("content-type"))
                headers.set("content-type", "application/x-www-form-urlencoded;charset=UTF-8");
        } else body = bodyValue == null ? new Uint8Array(0) : Make.uint8Array(bodyValue);
        super(body, false, bodyPresent);
        this.url = source ? source.url : String(input);
        this.method = String(init.method !== undefined ? init.method : source ? source.method : "GET").toUpperCase();
        if (!/^[!#$%&'*+.^_`|~0-9A-Za-z-]+$/.test(this.method) || ["CONNECT", "TRACE", "TRACK"].includes(this.method))
            throw new TypeError("Invalid request method.");
        this.headers = headers;
        this.credentials = init.credentials !== undefined ? init.credentials : source ? source.credentials : "same-origin";
        this.cache = init.cache !== undefined ? init.cache : source ? source.cache : "default";
        this.mode = init.mode !== undefined ? init.mode : source ? source.mode : "cors";
        this.redirect = init.redirect !== undefined ? init.redirect : source ? source.redirect : "follow";
        this.referrer = init.referrer !== undefined ? init.referrer : source ? source.referrer : "about:client";
        this.referrerPolicy = init.referrerPolicy !== undefined ? init.referrerPolicy : source ? source.referrerPolicy : "";
        this.integrity = init.integrity !== undefined ? init.integrity : source ? source.integrity : "";
        this.keepalive = init.keepalive === undefined ? !!(source && source.keepalive) : !!init.keepalive;
        this.signal = init.signal || (source && source.signal) || null;
        if (!["omit", "same-origin", "include"].includes(this.credentials))
            throw new TypeError("Invalid credentials mode.");
        if (!["same-origin", "no-cors", "cors"].includes(this.mode))
            throw new TypeError("Invalid request mode.");
        if (!["follow", "error", "manual"].includes(this.redirect))
            throw new TypeError("Invalid redirect mode.");
        if (this.cache !== "default" && !["no-store", "reload", "no-cache", "force-cache", "only-if-cached"].includes(this.cache))
            throw new TypeError("Invalid cache mode.");
        if (this.signal != null && (
            typeof this.signal.aborted !== "boolean" ||
            typeof this.signal.addEventListener !== "function" ||
            typeof this.signal.removeEventListener !== "function"
        )) throw new TypeError("Request.signal must be an AbortSignal.");
        this.timeout = init.timeout !== undefined ? Number(init.timeout) : source ? source.timeout : 30000;
        if (!Number.isFinite(this.timeout) || this.timeout < 0) throw new TypeError("Request timeout must be a non-negative number.");
        if ((this.method === "GET" || this.method === "HEAD") && this._hasBody)
            throw new TypeError("Request with GET or HEAD method cannot have a body.");
        if (this.method === "GET" || this.method === "HEAD") this._bytes = new Uint8Array(0);
    }
    clone() { return new Request(this); }
}

// ------------------------------------------------------------
// Response
// ------------------------------------------------------------
class Response extends Body {
    constructor(body = null, init = {}) {
        init = init == null ? {} : init;
        const bytes = body == null ? new Uint8Array(0) : Make.uint8Array(body);
        const status = init.status === undefined ? 200 : Number(init.status);
        const isError = init.type === "error";
        if (!Number.isInteger(status) || status > 599 ||
            (isError ? status !== 0 : status < 200))
            throw new RangeError("Response status must be 200-599, or 0 for an error response.");
        if ([204, 205, 304].includes(status) && body != null)
            throw new TypeError("Responses with status 204, 205, or 304 cannot have a body.");
        super(bytes, false, body != null);
        this.status = status;
        this.statusText = init.statusText || "";
        this.headers = new Headers(init.headers);
        this.url = init.url || "";
        this.redirected = !!init.redirected;
        this.type = init.type || "default";
        this.ok = this.status >= 200 && this.status <= 299;

    }
    clone() {
        if (this.bodyUsed) throw new TypeError("Body has already been consumed.");
        return new Response(this._hasBody ? this._bytes.slice() : null, this);
    }
    static error() { return new Response(null, { status: 0, type: "error" }); }
    static redirect(url, status = 302) {
        if (![301, 302, 303, 307, 308].includes(status)) throw new RangeError("Invalid redirect status.");
        return new Response(null, { status, headers: { Location: String(url) } });
    }
    static json(data, init = {}) {
        const options = Object.assign({}, init);
        const headers = new Headers(options.headers);
        if (!headers.has("content-type")) headers.set("content-type", "application/json");
        options.headers = headers;
        return new Response(JSON.stringify(data), options);
    }
}

// ------------------------------------------------------------
// Global exports
// ------------------------------------------------------------
globalThis.Headers = Headers;
globalThis.Request = Request;
globalThis.Response = Response;
if (typeof globalThis.AbortController === "undefined") globalThis.AbortController = DealAbortController;
if (typeof globalThis.AbortSignal === "undefined") globalThis.AbortSignal = DealAbortSignal;