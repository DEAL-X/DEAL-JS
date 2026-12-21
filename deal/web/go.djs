use ./browser;

command #go:start() {
    const address = arguments.length > 0 ? arguments[0] : null;
    const goingBack = address == null || String(address).trim() === "";
    application.Engine.Browser.IsCompleted = false;
    try {
        const result = arguments.length > 1
            ? application.Engine.Browser.Go(address, arguments[1])
            : application.Engine.Browser.Go(address);
        const url = result == null ? null : String(result);
        application.Engine.Browser.UpdateNavigation(url, goingBack);
        application.Engine.Browser.IsCompleted = url != null;
        return result;
    } catch (reason) {
        application.Engine.Browser.IsCompleted = false;
        throw reason;
    }
}

async command #goAsync:start() {
    const address = arguments.length > 0 ? arguments[0] : null;
    const goingBack = address == null || String(address).trim() === "";
    application.Engine.Browser.IsCompleted = false;
    try {
        const result = arguments.length > 1
            ? await application.Engine.Browser.GoAsync(address, arguments[1])
            : await application.Engine.Browser.GoAsync(address);
        const url = result == null ? null : String(result);
        application.Engine.Browser.UpdateNavigation(url, goingBack);
        application.Engine.Browser.IsCompleted = url != null;
        return result;
    } catch (reason) {
        application.Engine.Browser.IsCompleted = false;
        throw reason;
    }
}