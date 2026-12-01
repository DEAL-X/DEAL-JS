Use deal/web;

function assert(condition, message) {
    if (!condition) throw new Error(message);
}

async function runBrowserNavigationScopeSmokeTest() {
    const originalTabId = browser.Tab.Id;

    // Tab and Window operations must stay inside the current tab.
    await browser.Tab.LoadAsync("https://example.com/", 60000);
    assert(browser.Tab.Id === originalTabId, "browser.Tab.Load must reuse the current tab.");

    await browser.Tab.Window.NavigateAsync("https://example.org/", 60000);
    assert(browser.Tab.Id === originalTabId, "browser.Tab.Window.Navigate must stay in the same tab.");

    await browser.GoAsync("https://example.net/", 60000);
    assert(browser.Tab.Id === originalTabId, "browser.Go must navigate the active tab, not create another one.");

    await browser.Tab.Window.GoAsync(-1);
    assert(String(browser.Tab.Url).indexOf("example.org") >= 0, "Window.Go(delta) must use the active tab's history.");

    await browser.Tab.ReloadAsync();
    await browser.Tab.Window.SetLocationAsync("https://example.com/", false);
    assert(browser.Tab.Id === originalTabId, "Tab and Window navigation must preserve the tab identity.");

    // Browser.Load is intentionally different: it opens a new tab.
    const openedPage = await browser.LoadAsync("https://example.org/", 60000);
    assert(openedPage.TargetId !== originalTabId, "browser.Load must open a new tab.");
    assert(browser.Tab.Id === openedPage.TargetId, "The newly opened tab must become the active tab.");

    const newTabId = browser.Tab.Id;
    await browser.Tab.Window.LoadAsync("https://example.net/", 60000);
    assert(browser.Tab.Id === newTabId, "Window.Load must navigate only its owning tab.");

    await browser.Tab.Window.GoAsync("https://example.com/", 60000);
    assert(browser.Tab.Id === newTabId, "Window.Go(url) must not open another tab.");

    await browser.Tab.Window.GoBackAsync();
    await browser.Tab.Window.GoForwardAsync();
    await browser.Tab.Window.ReloadAsync();

    return true;
}

runBrowserNavigationScopeSmokeTest().catch(reason => {
    Log.error(String(reason));
    throw reason;
});
