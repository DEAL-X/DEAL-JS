use ./browser;

command #load:start() {
    if (arguments.length <= 0) return;
    const browser = application.Engine.Browser;
    const page = browser.Page
        ? browser.Load(...arguments)
        : browser.Open(...arguments);
    if (page) browser.UpdateNavigation(page.Url, false);
    return page;
}

async command #loadAsync:start() {
    if (arguments.length <= 0) return;
    const browser = application.Engine.Browser;
    const page = browser.Page
        ? await browser.LoadAsync(...arguments)
        : await browser.OpenAsync(...arguments);
    if (page) browser.UpdateNavigation(page.Url, false);
    return page;
}
