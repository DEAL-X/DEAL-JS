# DEAL.JS quick-start and practical guide

This guide introduces DEAL.JS through executable DEAL source. The browser API follows the familiar JavaScript browser-object shape, and ClearScript resolves public .NET member names without regard to casing. Therefore, DEAL examples use conventional JavaScript-style names such as `browser.tab`, `window.document`, and `getFile()`; PascalCase remains the public .NET naming convention.

## 1. Your first DEAL program

```deal
Use /deal/core;

Consider vals be [1, 2, 3];
For each value of vals,
    Print value;
```

DEAL instructions compile deterministically to JavaScript. Ordinary JavaScript may still be embedded when it is the clearest expression of a particular operation, but DEAL is the recommended source language for examples and application logic.

## 2. Load modules

`Use` loads a module into the compiler. `Reuse` explicitly processes it again:

```deal
Use /deal/core;
Use /deal/web;
Use /deal/query;
Use https://example.com/modules/selectors.djs;

Reuse /deal/query;
Reuse https://example.com/modules/selectors.djs;
```

Both statements use the shared resource and path resolution. `Use` skips a dependency already registered by the compiler; `Reuse` processes it again. Reuse does not independently guarantee a fresh remote download.

## 2.1 Resource address conventions

All local and remote resource APIs use the same address rules. In particular, a leading single slash is the explicit application-root marker:

| Address | Meaning |
|---|---|
| `/deal/core` | Application-root-relative module or resource |
| `lib/file` | Process working-directory-relative local path |
| `./lib/file` | Relative to the directory of the source file making the request |
| `../lib/file` | Relative to the parent of the source file's directory |
| `~/lib/file` | Relative to the current user's home directory |
| `C:\\lib\\file` or `\\\\server\\share\\file` | Absolute local path |
| `https://example.com/lib/file` | Absolute remote URL |
| `//example.com/lib/file` | Protocol-relative remote URL; inherits the HTTP(S) scheme from its base, or defaults to HTTPS |
| `/assets/core.js` with a remote base | Origin-root-relative remote URL |

Use the explicit application-root form for built-in DEAL modules:

```deal
Use /deal/core;
Use /deal/web;
Use /deal/query;

// Relative imports remain relative to this source file.
Use ./helpers;
Use ../shared/config;
```

A plain address such as `lib/file` is intentionally not source-relative and does not become remote merely because a remote page is active. For remote sibling modules, use `./` or `../` while the source URL is available as the base. A leading slash is context-sensitive: with a local filesystem context it is application-root-relative; with an HTTP(S) base URL it resolves from that URL's origin root. Query-only and fragment-only references follow standard URI rules, and percent-escaped URL path segments are preserved. For a POSIX absolute local path, use a `file:///...` URI so it cannot be confused with the application-root marker.

The .NET host should set `engine.Resource.ApplicationDirectory` to the application's resource root. `CurrentDirectory` is managed as the active local source-file directory while DEAL compiles or executes that file.

## 3. Navigate at browser and tab scope; access the native window

Navigation operations are available on `browser` and `browser.tab`. The `browser.window` member is reserved for the page's live native JavaScript `window` object, so navigation and tab lifecycle operations stay on `browser.tab`. The timeout defaults to the selected driver's setting.

```deal
Use /deal/core;
Use /deal/web;

// Browser scope: Load opens a new tab; Go/Navigate use the active tab.
Consider openedPage be browser.load("https://example.com", 60000);
browser.go("https://example.org/results", 60000);

// Tab scope: all operations below stay in this tab.
Consider tab be browser.tab;
tab.load("https://example.net", 60000);
tab.navigate("https://example.org", 60000);
tab.goBack();
tab.goNext();
tab.go(-1);
tab.reload();

// Window scope: access the page's native JavaScript window and its objects.
tab.window.document.title;
tab.window.location.href;

// browser.tab always resolves the currently displayed tab.
```

The browser-facing convenience methods are synchronous. Their explicitly named `...Async()` counterparts are awaitable.

The same browser-object API is available through Chrome, Edge, and Firefox. The default .NET host configuration selects Chrome; the selected driver is injected when constructing the browser provider:

- `browser.load(url, timeout)` opens a new tab and returns its `BrowserTab`.
- `browser.go(url, timeout)` and `browser.navigate(url, timeout)` navigate the currently active tab.
- `browser.tab` resolves the currently displayed `BrowserTab`. The tab itself exposes the page execution, evaluation, document, navigation, file-picker, and completion APIs; there is no separate BrowserPage object.
- `browser.tab` also exposes `IsLoaded` for document readiness and `IsCompleted` for the completion monitor, which waits for document readiness, tracked requests/resources, and a quiet DOM interval.
- Its `load`, `navigate`, `go`, `goBack`, `goNext`, `reload`, `setLocation`, `locate`, and `relocate` methods stay within that tab.
- `browser.window` is a live dynamic proxy for the page's native JavaScript `window`. Native properties, nested objects, array-like indexing, assignments, and method calls are forwarded through the selected browser protocol. Use `browser.tab` for navigation and tab lifecycle operations.
- `go(url, timeout)` navigates to an address; `go(delta)` moves through the tab's history. These are browser.tab operations, not members of the native `window` object.
- `browser.open(url)` is the tab-handle convenience operation, while `browser.close()` closes the browser instance.
- `browser.tab.close()` closes the owning tab and refreshes the current-tab reference; `browser.window.close()` is the native JavaScript method; `browser.close()` closes the browser instance.
- `browser.tabs` returns the `BrowserTabs` collection directly; each item is a `BrowserTab` handle. `browser.tabs.get(id)` retrieves a tab by ID.
- `browser.activate(tab)` activates a tab and updates the current-tab reference.

### DEAL navigation commands and global state

The DEAL `load` and `go` commands are synchronous by default and update global navigation handlers before returning. Their `loadAsync` and `goAsync` counterparts return Promises and update the same handlers when navigation completes. Both forms refresh the global `tab`, `window`, and `document` references to the browser's newly current tab.

```deal
// The default load/go commands are synchronous.
const firstPage = load("https://example.com/");
Print(current);
Print(back);
Print(next);
Print(loaded);

const secondUrl = go("https://example.org/");
Print(current);
Print(back);
Print(next);

go(null); // Navigate one entry backward
Print(current);
Print(next);

// Use the explicit asynchronous counterparts when composing asynchronous work.
Will loadAsync("https://example.net/");
then Print its Url;
otherwise Log error argument;
```

`current`, `back`, and `next` are URL strings or `null`, not browser-history entry objects. They describe the adjacent entries known through DEAL's `load` and `go` commands. A new `load` starts a new tracked sequence; `go(url)` discards tracked forward entries; and `go(null)` moves backward while keeping the known forward entry in `next`. They do not expose the browser's complete native history or automatically track navigation performed outside DEAL. `loaded` is false while `load`/`go` is executing or after failure, and true after successful navigation.

Select the browser from the .NET host. Chrome is the backward-compatible default; Edge shares the Chromium driver implementation, while Firefox uses WebDriver BiDi:

```csharp
using MiMFa.Net.Browsers;
using MiMFa.Net.Browsers.Drivers;

// Replace the default browser created by the engine.
engine.Browser.Dispose();
engine.Browser = new Browser(driver: new EdgeDriver());

// Or select Firefox (geckodriver must be installed or driverPath supplied).
engine.Browser.Dispose();
engine.Browser = new Browser(driver: new FirefoxDriver());
```

`BrowserTabs` is itself the tab collection (`List<BrowserTab>`); there is no separate tab-info DTO. Each `BrowserTab` is a lightweight handle that resolves its page session only when a page operation or page-backed property is used.

The browser provider delegates common operations to a protocol-neutral browser session. Chromium-only services such as download behavior, permission overrides, and browser runtime information are optional capabilities; unsupported capabilities throw `NotSupportedException` rather than sending CDP commands to Firefox.

## 4. Synchronous properties and methods

Browser properties return values, not .NET `Task` objects. This includes properties such as:

```deal
Consider title be browser.window.document.title;
Consider url be browser.window.location.href;
Consider historyLength be browser.window.history.length;
Consider isOnline be browser.window.navigator.onLine;
Consider screenWidth be browser.window.screen.width;
Consider frameCount be browser.windows.length;
Consider tabs be browser.tabs;
```

The non-`Async` convenience methods are synchronous too:

```deal
Consider tab be browser.open("https://example.com");
Consider heading be browser.window.document.querySelector("h1");
Consider allHeadings be browser.window.document.querySelectorAll("h1");

Consider stored be browser.window.localStorage.getItem("sample");
browser.window.localStorage.setItem("sample", "value");

Consider handles be browser.tab.open();
Consider file be handles[0].getFile();
Consider content be file.text();
```

The corresponding explicitly named `...Async()` methods remain asynchronous and return Tasks. Use them from JavaScript with `await` when asynchronous composition is desired. For example, `GetFileAsync()`, `ReadTextAsync()`, and `NavigateAsync()` remain awaitable; `GetFile()`, `Text()`, and `Navigate()` are synchronous convenience methods.

Synchronous calls that access the selected browser block the calling host thread until the operation completes. They are synchronous at the JavaScript-facing API boundary; they are not local, in-process DOM reads.

## 5. Fetch web resources

The default Fetch API and buffered response-body readers are synchronous. The request blocks until the response is received; body readers then return their values directly:

```deal
Consider response be fetch("https://example.com/data", {
    method: "GET",
    headers: { "Accept": "application/json" },
    timeout: 15000
});

If response.ok, begin:
    Consider data be response.json();
    Print data;
end;
else,
    Log error "Request failed with status " + response.status;
```

Use the explicit `...Async` counterparts when Promise-based composition is required. `fetchAsync()`, `textAsync()`, `jsonAsync()`, `blobAsync()`, `arrayBufferAsync()`, and `formDataAsync()` return Promises:

```deal
Will fetchAsync("https://example.com/data");
then argument jsonAsync();
then Print argument;
otherwise begin:
    Log error argument;
end;
```

`WILL` creates and chains a JavaScript Promise; it does not move a synchronous call to a background thread. Use an asynchronous method such as `fetchAsync()` when the operation itself should be asynchronous.

The host transport supports HTTP and HTTPS, common request methods, request and response headers, byte-safe bodies, redirects, timeouts, cancellation, and a host cookie jar. It is not a complete browser Fetch implementation: browser CORS policy, service workers, browser cache modes, opaque `no-cors` responses, browser referrer policy, integrity checks, keepalive semantics, and streaming response bodies are not implemented.

The global `fetched` handler is false while a request is pending or after it rejects. It becomes true once Fetch has constructed and returned a `Response`. HTTP error statuses still count as received responses, so use `response.ok` or `response.status` to check HTTP success.

At the .NET layer, the transport types live in `MiMFa.Net.Fetch` (`Transfer` and `FetchRequest`), separately from the browser provider in `MiMFa.Net.Browsers`. The shared address `Router` remains in `MiMFa.Net`. The DEAL `fetch()` function uses this transport internally.

The ClearScript V8 host must enable `V8ScriptEngineFlags.EnableTaskPromiseConversion` so explicitly asynchronous .NET Task results can be awaited from JavaScript.

## 6. Work with local files

Browser navigation, Fetch, the legacy `Send` helper, and module resolution share the configured `Router`:

```deal
browser.tab.load("./SAMPLE.md");

Consider response be fetch("./SAMPLE.md");
Consider html be response.text();
```

Configure the base directory from the .NET host when needed:

```csharp
engine.Resource.CurrentDirectory = @"D:\Projects\MyScraper";
engine.RootAddress = "https://example.com/app/";
```

The selected browser loads local files through `file://` and applies its normal security restrictions. Host Fetch supports local-file `GET` and `HEAD` requests. Local file reads do not use HTTP cookies or HTTP request headers.

## 7. File System Access API

The browser's native file pickers are exposed through `browser.tab.open()` and `browser.tab.save()` when supported by the selected browser and security context. Their non-`Async` forms return file handles synchronously:

```deal
Consider handles be browser.tab.open();
Consider selectedFile be handles[0].getFile();
Consider selectedText be selectedFile.text();

Consider saveHandle be browser.tab.save("{\"suggestedName\":\"deal-output.txt\"}");
saveHandle.writeText("Created through DEAL.JS.");
```

The explicit asynchronous counterparts remain available as `OpenAsync()`, `SaveAsync()`, `GetFileAsync()`, `ReadTextAsync()`, and `WriteTextAsync()`. The browser enforces its secure-context, permission, and transient-user-activation requirements. Dispose remote file handles when they are no longer needed.

## 8. Current-tab tracking

The provider does not assume that the first item returned by a browser protocol is active. Reading `browser.tab` resolves the page the selected browser currently displays. Chromium uses CDP and Firefox uses WebDriver BiDi; both resolve the visible page through `document.visibilityState`. This also tracks tab switches performed directly in the browser UI.

After `browser.tab.close()` closes the current tab, the provider waits for the browsing context to disappear, identifies the remaining visible page, and updates its current-tab reference. If the browser is minimized and no visible page is reported, it falls back to an adjacent tab. Closing the last tab creates a replacement blank tab so the browser remains available.

## 9. Built-in collection instructions

`select` and `collect` are built-in DEAL **Start instructions**, handled through the same tokenizer, parser, and assembler pipeline as other start instructions such as `will`. They are not registered as function keywords. The assembler translates them into calls to the shared `Select.select` and `Select.collect` helpers in the core runtime. Ordinary use does not require importing the optional `deal/query` selector library.

```deal
Use /deal/core;

Consider people be [
    { Name: "Ada", Language: "Analytical Engine" },
    { Name: "Grace", Language: "COBOL" },
    { Name: "Ada", Language: "ALGOL" }
];

Consider selected be select Name, Language from people;
Consider names be select Name from people;

// Rename projected fields with AS; aliases are output keys, not expressions.
Consider renamed be select Name as Person, Language as Dialect from people;
Consider uniqueNames be people distinct by Name;
Consider uniquePeople be people distinct by Name, Language;

Consider summary be collect({ Category: "people" }, { Count: people.length });
```

Bare identifiers before `from` are compiled as property-name strings. `AS` assigns an output key while retaining the original property as the source field (for example, `select Name as Person, Language as Dialect from people`). The expression after `from` remains the source argument. Quoted selectors and the existing array, object-mapping, and function projection forms remain supported.

`distinct` without `by` removes repeated values. `distinct by Name, Language` keeps the first record for each combination of those property values. The optional `select all`, `select any`, and `select one` selector extensions remain available from `deal/query/select`.

## 10. Runnable samples and compiler tests

The executable tutorials and practical workflows are maintained in the [DEAL Console sample collection](https://github.com/DEAL-X/Console/tree/development/Sample). Start with its [sample overview](https://github.com/DEAL-X/Console/blob/development/Sample/README.md), then follow the numbered lessons. The collection includes language fundamentals, built-in collection instructions, browser and Fetch workflows, local files, asynchronous operations, and practical data-processing examples.

This repository keeps compiler fixtures and focused runtime smoke tests under [`test/`](test/README.md). The test guide describes how to run the compiler regression project and which checks require a configured browser or host.

Collection-query syntax includes `where` (filter), `order by` (multi-key sort), and `limit count, offset` (paging). For example:

```deal
Use /deal/core;
Consider vals be [7, 5, 1, 3, 6, 5, 9, 1];
Consider largeValues be vals where > 5;
Print largeValues; // [7, 6, 9]
```

The newer built-in data-shaping instructions are `select`, `collect`, and `distinct by`; examples and explanations are in Lesson 03. Browser tutorials require a configured supported driver; network tutorials require network access.

DEAL.JS runs on ClearScript V8 with `V8ScriptEngineFlags.EnableArrayConversion` enabled. ClearScript marshals a JavaScript array as a CLR `object[]`; it does not construct a strongly typed `string[]` from a JavaScript array. Consequently, pass arrays directly only when the target API accepts the converted array type, or provide a narrow array adapter for APIs whose main implementation accepts a generic collection interface.

For a resource API whose main implementation accepts `IEnumerable<string>`, the array adapter can infer the array element type and forward converted values to that implementation:

```csharp
public virtual void SetFileLines<T>(string path, T[] lines, Encoding encoding = null)
    => SetFileLines(path, lines?.Select(line => line?.ToString()), encoding);

public virtual void SetFileLines(string path, IEnumerable<string> lines, Encoding encoding = null)
{
    // Main implementation
}
```

The array adapter is added only to the APIs that need it. The `IEnumerable<string>` method remains the main implementation; no general `object` overloads or JavaScript-side CLR collection converters are required. The shared `File` and `Local` modules pass ordinary JavaScript arrays and strings to the resource API.

An explicit CLR dictionary conversion remains available for APIs that specifically require `Dictionary<TKey, TValue>`. It is provided by `Make.dictionaryObject` in `deal/make/object.djs`; ordinary JavaScript objects, arrays, and scalar values should be passed directly whenever the target API accepts them. The converter requires ClearScript's `ExtendedHostFunctions` to be exposed as the global `host` object:

```csharp
engine.AddHostObject("host", new ExtendedHostFunctions());
```

Use `Use /deal/make;` to load the Make directory. Its directory entry file and sibling modules are processed by normal directory resolution, so there is no need to import `deal/make/object` or `deal/make/.djs` separately.
