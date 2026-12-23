use ./browser;

command #load:start() {
    try {
        if(arguments.length <= 0) return;
        const page = application.Engine.Browser.Open(...arguments);
        if (page) application.Engine.Browser.UpdateNavigation(page.Url, false);
        return page;
    } catch (reason) {
        throw reason;
    }
}

async command #loadAsync:start() {
    try {
        if(arguments.length <= 0) return;
        const page = await application.Engine.Browser.OpenAsync(...arguments);
        if (page) application.Engine.Browser.UpdateNavigation(page.Url, false);
        return page;
    } catch (reason) {
        throw reason;
    }
}