// Browser runtime test: BrowserPage lifecycle, BrowserPages collection, activation, and chaining.
use /deal/web;

{
    const _test_name = local.name(".");
    log.subject(`${_test_name} RUNTIME TEST STARTED!`);

    let first = null;
    let second = null;

    try {
        first = browser.open("about:blank");
        if (first == null || !first.id)
            throw new Error("Browser.open did not create and return a BrowserPage.");

        if (typeof first.IsLoaded !== "boolean" ||
            typeof first.IsCompleted !== "boolean" ||
            typeof first.WaitToComplete !== "boolean")
            throw new Error("BrowserPage readiness/completion properties are unavailable.");

        second = browser.open("about:blank");
        if (second == null || second.id === first.id)
            throw new Error("Opening a second page did not create a distinct page.");

        const pages = browser.pages;
        if (pages == null || pages.Count < 2)
            throw new Error("BrowserPages did not expose the open page collection.");

        first.Activate();
        if (browser.page.id !== first.id)
            throw new Error("BrowserPage.Activate did not update the active page.");

        const chained = first.Load("about:blank");
        if (chained == null || chained.id !== first.id)
            throw new Error("BrowserPage.Load did not return the same page for chaining.");

        if (first.window.document == null)
            throw new Error("The activated BrowserPage did not expose its native document.");

        const windows = first.windows;
        if (windows == null || typeof windows.Refresh !== "function" ||
            typeof windows.RefreshAsync !== "function")
            throw new Error("BrowserWindows did not expose its refreshable frame-window collection.");
        windows.Refresh();

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    } finally {
        if (second != null) second.Close();
        if (first != null) first.Close();
    }
}
