// Run in a ClearScript host with a configured browser provider.
use /deal/web;

{
    let _test_name = local.name(".");
    log.subject(`${_test_name} SMOKE TEST STARTED!`);

    browser.page.Load("about:blank");

    try {
        const page = browser.page;
        if (!page || !page.id)
            throw new Error("The current BrowserPage was not available.");
        if (typeof page.IsLoaded !== "boolean" || typeof page.IsCompleted !== "boolean")
            throw new Error("BrowserPage document readiness/completion properties are unavailable.");

        const document = page.window.document;
        document.body.innerHTML = '<main><h1>DEAL.JS</h1><a href="https://example.com/">Example</a></main>';

        const window = page.window;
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
        if (page.GetTitle() !== "BrowserObject smoke test" || !page.GetDocumentHtml().includes("DEAL.JS"))
            throw new Error("The unified BrowserPage document methods failed.");

        window.__dealObjectProxySmokeTest = true;
        if (window.__dealObjectProxySmokeTest !== true)
            throw new Error("Dynamic window property access failed.");
        delete window.__dealObjectProxySmokeTest;

        Print { browserPageCompleted: page.IsCompleted };
        log.success(`${_test_name} smoke test is done successfully!`);
    }
    finally {
        browser.page.Close();
    }
}
