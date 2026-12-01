Use deal/web;

function assert(condition, message) {
    if (!condition) throw new Error(message);
}

async function runFetchHandlersSmokeTest() {
    const response = await fetch("https://example.com/");
    assert(fetched === true, "fetched must be true after a Response is returned.");
    assert(response instanceof Response, "fetch must return a Response instance.");

    let rejected = false;
    try {
        await fetch("http://[");
    } catch (reason) {
        rejected = true;
    }

    assert(rejected, "The invalid URL should reject the Fetch operation.");
    assert(fetched === false, "fetched must reset to false after a rejected request.");
    return true;
}

runFetchHandlersSmokeTest().catch(reason => {
    Log.error(String(reason));
    throw reason;
});
