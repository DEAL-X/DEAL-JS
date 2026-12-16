use ./browser;

function WEB_loadResult(page) {
    current = page && page.Url != null ? String(page.Url) : null;
    _WEB_navigationEntries = current === null ? [] : [current];
    _WEB_navigationIndex = current === null ? -1 : 0;
    back = null;
    next = null;
    loaded = current !== null;
    BROWSER_initializeHandlers(true);
    return page;
}

command #load:start() {
    loaded = false;
    try {
        if(arguments.length <= 0) return BROWSER_initializeHandlers(false);
        return WEB_loadResult(application.Engine.Browser.Load(...arguments));
    } catch (reason) {
        loaded = false;
        throw reason;
    }
}

async command #loadAsync:start() {
    loaded = false;
    try {
        if(arguments.length <= 0) return BROWSER_initializeHandlers(false);
        const page = await application.Engine.Browser.LoadAsync(...arguments);
        return WEB_loadResult(page);
    } catch (reason) {
        loaded = false;
        throw reason;
    }
}