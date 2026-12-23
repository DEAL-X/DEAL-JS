// Run in a ClearScript host with a configured browser provider.
use /deal/web;

{
    browser.Load("about:blank");

    try {
        const tab = browser.tab;
        if (!tab || !tab.id)
            throw new Error("The current BrowserTab was not available.");
        if (typeof tab.IsLoaded !== "boolean" || typeof tab.IsCompleted !== "boolean")
            throw new Error("BrowserTab document readiness/completion properties are unavailable.");

        const document = tab.window.document;
        document.body.innerHTML = '<main><h1>DEAL.JS</h1><a href="https://example.com/">Example</a></main>';

        const window = tab.window;
        if (window.document.title !== document.title || window.document.defaultView.document.title !== document.title)
            throw new Error("Nested WindowProxy access failed.");

        const querySelector = document.querySelector;
        const heading = querySelector("h1");
        if (heading.innerText !== "DEAL.JS")
            throw new Error("Nested property access or querySelector() invocation failed.");

        const link = document.links[0];
        if (link.href !== "https://example.com/" || document.links.length != 1)
            throw new Error("Remote object references or indexed access failed.");

        window.name = "DEAL.JS BrowserObject";
        if (window.name !== "DEAL.JS BrowserObject")
            throw new Error("Dynamic property assignment failed.");

        window.scrollTo(0, 100);
        document.title = "BrowserObject smoke test";
        if (window.document.title !== "BrowserObject smoke test")
            throw new Error("Nested property assignment failed.");
        if (tab.GetTitle() !== "BrowserObject smoke test" || !tab.GetDocumentHtml().includes("DEAL.JS"))
            throw new Error("The unified BrowserTab document methods failed.");

        window.__dealObjectProxySmokeTest = true;
        if (window.__dealObjectProxySmokeTest !== true)
            throw new Error("Dynamic window property access failed.");
        delete window.__dealObjectProxySmokeTest;

        log info ("BrowserTab completion state: " + tab.IsCompleted);
        log success "This smoke test is done successfully!";
    }
    finally {
        browser.tab.Close();
    }
}
