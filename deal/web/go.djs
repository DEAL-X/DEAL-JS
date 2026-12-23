use ./browser;

command #go:start() {
    const address = arguments.length > 0 ? arguments[0] : null;
    const goingBack = address == null || String(address).trim() === "";
    try {
        const browser = application.Engine.Browser;
        const page = browser.Page;
        const result = page
            ? (arguments.length > 1 ? page.Go(address, arguments[1]) : page.Go(address))
            : browser.OpenPage(address, arguments.length > 1 ? arguments[1] : 0);
        const url = result == null ? null : String(result);
        application.Engine.Browser.UpdateNavigation(url, goingBack);
        return result;
    } catch (reason) {
        throw reason;
    }
}

async command #goAsync:start() {
    const address = arguments.length > 0 ? arguments[0] : null;
    const goingBack = address == null || String(address).trim() === "";
    try {
        const browser = application.Engine.Browser;
        const page = browser.Page;
        const result = page
            ? (arguments.length > 1 ? await page.GoAsync(address, arguments[1]) : await page.GoAsync(address))
            : await browser.OpenPageAsync(address, arguments.length > 1 ? arguments[1] : 0);
        const url = result == null ? null : String(result);
        application.Engine.Browser.UpdateNavigation(url, goingBack);
        return result;
    } catch (reason) {
        throw reason;
    }
}