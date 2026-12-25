command Make.string (obj = null) {
    if (obj === null || obj === undefined)
        return null;

    if (typeof obj === "string")
        return obj;

    if (typeof obj === "object") {
        // DOM values must be handled before JSON serialization.
        const isInstance = name => typeof globalThis[name] === "function" && obj instanceof globalThis[name];

        if (isInstance("HTMLInputElement")) return obj.value;
        if (isInstance("HTMLImageElement")) return obj.src;
        if (isInstance("HTMLSourceElement")) return obj.src;
        if (isInstance("HTMLIFrameElement")) return obj.src;
        if (isInstance("HTMLScriptElement")) return obj.src || obj.textContent;
        if (isInstance("HTMLStyleElement")) return obj.textContent;
        if (isInstance("HTMLProgressElement")) return obj.value;
        return obj.value || obj.src || obj.innerText || obj.textContent || JSON.stringify(obj);
    }

    return JSON.stringify(obj);
};