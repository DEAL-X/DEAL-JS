Use deal/web;

function assert(condition, message) {
    if (!condition) throw new Error(message);
}

async function runNavigationHandlersSmokeTest() {
    const firstPage = await load("https://example.com/");
    const firstUrl = String(firstPage.Url);

    assert(loaded === true, "loaded must be true after load completes.");
    assert(current === firstUrl, "current must contain the loaded page URL.");
    assert(back === null && next === null, "load opens a new tab and resets the tracked history.");
    assert(tab !== null && window !== null && document !== null, "load must refresh tab, window, and document.");

    const secondUrl = String(await go("https://example.org/"));
    assert(loaded === true, "loaded must be true after go completes.");
    assert(current === secondUrl, "current must contain the latest navigated URL.");
    assert(back === firstUrl, "back must contain the previous URL.");
    assert(next === null, "next must be null after a new navigation.");

    const thirdUrl = String(await go("https://example.net/"));
    assert(current === thirdUrl && back === secondUrl, "a second navigation must advance the tracked history.");

    const returnedUrl = String(await go(null));
    assert(current === returnedUrl && current === secondUrl, "go(null) must navigate to the previous entry.");
    assert(back === firstUrl, "back must move to the entry before the current one.");
    assert(next === thirdUrl, "next must preserve the forward entry after going back.");

    await go(null);
    assert(current === firstUrl, "a second go(null) must move back another entry.");
    assert(back === null && next === secondUrl, "back and next must describe the adjacent known entries.");
    assert(tab !== null && String(tab.Url) === current, "tab must refresh to the current browser tab.");
    assert(window !== null && document !== null, "window and document must refresh after navigation.");

    return true;
}

runNavigationHandlersSmokeTest().catch(reason => {
    Log.error(String(reason));
    throw reason;
});
