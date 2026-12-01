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

    await go(null);
    Print("After going back: " + current);
    Print("Forward URL: " + next);
}

main().catch(reason => Log.error(String(reason)));
