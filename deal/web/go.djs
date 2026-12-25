use ./browser;

command #go:start() {
    const browser = application.Engine.Browser;
    const address = arguments.length > 0 ? arguments[0] : null;
    const goingBack = address == null || String(address).trim() === "";
    const page = browser.Page;
    const result = page
        ? (arguments.length > 1 ? page.Go(address, arguments[1]) : page.Go(address))
        : browser.Open(address, arguments.length > 1 ? arguments[1] : 0);
    browser.UpdateNavigation(result?.Url ?? null, goingBack);
    return result;
}

async command #goAsync:start() {
    const browser = application.Engine.Browser;
    const address = arguments.length > 0 ? arguments[0] : null;
    const goingBack = address == null || String(address).trim() === "";
    const page = browser.Page;
    const result = page
        ? (arguments.length > 1 ? await page.GoAsync(address, arguments[1]) : await page.GoAsync(address))
        : await browser.OpenAsync(address, arguments.length > 1 ? arguments[1] : 0);
    browser.UpdateNavigation(result?.Url ?? null, goingBack);
    return result;
}
