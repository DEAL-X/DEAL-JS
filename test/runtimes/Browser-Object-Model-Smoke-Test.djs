// Run in a ClearScript host with a configured browser provider.
use /deal/web;

{
    browser.Load("about:blank");

    try {
        const document = browser.Tab.Window.document;
        document.body.innerHTML = '<main><h1>DEAL.JS</h1><a href="https://example.com/">Example</a></main>';

        const window = browser.Tab.Window;
        if (window.window.document.title !== document.title || window.document.defaultView.document.title !== document.title)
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

        window.__dealObjectProxySmokeTest = true;
        if (window.__dealObjectProxySmokeTest !== true)
            throw new Error("Dynamic window property access failed.");
        delete window.__dealObjectProxySmokeTest;

        log success "This smoke test is done successfully!";
    }
    finally {
        browser.Tab.Close();
    }
}
