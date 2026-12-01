Use deal/web;

function assert(condition, message) {
    if (!condition) throw new Error(message);
}

async function runNavigationHandlersSmokeTest() {
    const firstPage = await load("https://example.com/");
    const firstUrl = String(firstPage.Url);

    assert(loaded === true, "loaded must be true after load completes.");
    assert(current === firstUrl, "current must contain the loaded page URL.");
    assert(back === null && next === null, "load opens a new tab and clears unknown history values.");

    const secondUrl = String(await go("https://example.org/"));
    assert(loaded === true, "loaded must be true after go completes.");
    assert(current === secondUrl, "current must contain the latest navigated URL.");
    assert(back === firstUrl, "back must contain the URL before the latest go.");
    assert(next === null, "next must be cleared after a new forward navigation.");

    const returnedUrl = String(await go(null));
    assert(loaded === true, "loaded must be true after going back.");
    assert(current === returnedUrl && current === firstUrl, "current must follow the browser's back navigation.");
    assert(next === secondUrl, "next must contain the URL that was left when going back.");
    assert(back === null, "back must be null when no earlier DEAL-managed entry is known.");
    assert(tab !== null && String(tab.Url) === current, "tab must refresh to the newly current browser tab.");

    return true;
}

runNavigationHandlersSmokeTest().catch(reason => {
    Log.error(String(reason));
    throw reason;
});
