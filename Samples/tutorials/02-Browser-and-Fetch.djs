Use deal/web;

async function main() {
    const page = await load("https://example.com/");
    Print("Loaded: " + loaded);
    Print("Current URL: " + current);
    Print("Back: " + back);
    Print("Next: " + next);

    const response = await fetch(current, {
        method: "GET",
        headers: { "Accept": "text/html" },
        timeout: 15000
    });
    Print("Fetched: " + fetched);
    Print("HTTP status: " + response.status);
    if (response.ok)
        Print(await response.text());

    const destination = await go("https://example.org/");
    Print("Current URL: " + current);
    Print("Previous URL: " + back);
    Print("Loaded: " + loaded);

    // Browser-level navigation targets the active tab; Load opens a new tab.
    await browser.GoAsync("https://example.net/", 60000);

    // Tab and Window navigation stay inside the selected tab.
    await browser.Tab.Window.GoAsync("https://example.org/", 60000);
    await browser.Tab.GoAsync(-1);
    await browser.Tab.Window.ReloadAsync();

    await go(null);
    Print("After going back: " + current);
    Print("Forward URL: " + next);
}

main().catch(reason => Log.error(String(reason)));
