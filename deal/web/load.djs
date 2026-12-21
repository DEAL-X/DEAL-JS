use ./browser;

command #load:start() {
    application.Engine.Browser.IsCompleted = false;
    try {
        if(arguments.length <= 0) return;
        const page = application.Engine.Browser.Load(...arguments);
        if (page) application.Engine.Browser.UpdateNavigation(page.Url, false);
        application.Engine.Browser.IsCompleted = page != null;
        return page;
    } catch (reason) {
        application.Engine.Browser.IsCompleted = false;
        throw reason;
    }
}

async command #loadAsync:start() {
    application.Engine.Browser.IsCompleted = false;
    try {
        if(arguments.length <= 0) return;
        const page = await application.Engine.Browser.LoadAsync(...arguments);
        if (page) application.Engine.Browser.UpdateNavigation(page.Url, false);
        application.Engine.Browser.IsCompleted = page != null;
        return page;
    } catch (reason) {
        application.Engine.Browser.IsCompleted = false;
        throw reason;
    }
}