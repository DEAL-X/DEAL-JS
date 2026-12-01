use ./browser;

async command #Load:start() {
    loaded = false;
    try {
        const page = await application.Engine.Browser.LoadAsync(...arguments);
        current = page && page.Url != null ? String(page.Url) : null;
        _BROWSER_navigationEntries = current === null ? [] : [current];
        _BROWSER_navigationIndex = current === null ? -1 : 0;
        back = null;
        next = null;
        loaded = current !== null;
        await BROWSER_initializeHandlers(true);
        return page;
    } catch (reason) {
        loaded = false;
        throw reason;
    }
}