use ./browser;

command #load:start() {
    try {
        if(arguments.length <= 0) return;
        const page = application.Engine.Browser.OpenPage(...arguments);
        if (page) application.Engine.Browser.UpdateNavigation(page.Url, false);
        return page;
    } catch (reason) {
        throw reason;
    }
}

async command #loadAsync:start() {
    try {
        if(arguments.length <= 0) return;
        const page = await application.Engine.Browser.OpenPageAsync(...arguments);
        if (page) application.Engine.Browser.UpdateNavigation(page.Url, false);
        return page;
    } catch (reason) {
        throw reason;
    }
}