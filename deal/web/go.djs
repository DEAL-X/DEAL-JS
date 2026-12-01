use ./browser;

async command #Go:start() {
    loaded = false;
    const address = arguments.length > 0 ? arguments[0] : null;
    const previous = current;
    try {
        const result = arguments.length > 1
            ? await application.Engine.Browser.Go(address, arguments[1])
            : await application.Engine.Browser.Go(address);
        current = result == null ? null : String(result);
        if (address == null || String(address).trim() === "") {
            next = previous;
            back = null;
        } else {
            back = previous;
            next = null;
        }
        loaded = current !== null;
        BROWSER_initializeHandlers(true);
        return result;
    } catch (reason) {
        loaded = false;
        throw reason;
    }
}