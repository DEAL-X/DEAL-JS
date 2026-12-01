use ./browser;

async command #Load:start() {
    loaded = false;
    try {
        const page = await application.Engine.Browser.Load(...arguments);
        current = page && page.Url != null ? String(page.Url) : null;
        back = null;
        next = null;
        loaded = current !== null;
        BROWSER_initializeHandlers(true);
        return page;
    } catch (reason) {
        loaded = false;
        throw reason;
    }
}