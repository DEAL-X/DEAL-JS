# DEAL.JS quick-start and practical guide

This guide introduces DEAL.JS through executable DEAL source. The browser API follows the familiar JavaScript browser-object shape, and ClearScript resolves public .NET member names without regard to casing. Therefore, DEAL examples use conventional JavaScript-style names such as `browser.page`, `window.document`, and `getFile()`; PascalCase remains the public .NET naming convention.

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

## 3. Invoke functions and methods with BY

Use `by` to begin an argument list without writing parentheses. The core operators module reserves `on`, `to`, `from`, `into`, and `that` as aliases of `by`. The tokenizer normalizes every alias to `by` before parsing, so the parser and assembler only need to handle the canonical instruction. For example, `select Name from people` is internally processed as `select Name by people`. Load `/deal/core` to enable the aliases. Positional and named arguments can be mixed; an empty `by` invokes a member with no arguments.

```deal
Use /deal/core;

function combine(value, path) => value + path;

Consider result be combine by "data", path: "/test";
Consider same be combine on "data", path: "/test";

Use /deal/data/file;
Consider path be Temporary.path("by-example.txt");
Consider myFile be new File by path, "utf8";
myFile clear by;
myFile.clear by;
```

The constructor form compiles to an ordinary JavaScript `new File(path, "utf8")`. A function call containing named arguments is normalized through `DEAL.invoke`, with positional values represented by numeric keys. The empty member form compiles to a normal method call such as `myFile.clear()`.
Use `by` for empty calls. `it` and `its` are current-context identifier aliases, not empty-call markers.

## 4. Open pages, navigate pages, and access the native window

`Browser` inherits from `BrowserPage`, exposing the complete page API directly alongside its browser-specific features. Page operations called on `browser` target its currently active page; `browser.open()` creates a new page, while `page.open()` navigates that same page and clears its complete navigation history. `browser.load()` and `page.load()` navigate normally. Navigation operations return the affected `BrowserPage`, so calls can be chained. `WaitToComplete` defaults to `false` (wait for document loading); set it to `true` to additionally wait until tracked resources and network activity settle. The timeout defaults to the selected driver's setting.

```deal
Use /deal/core;
Use /deal/web;

// Browser.open creates a new page; BrowserPage.open resets history in the selected page.
Consider openedPage be browser.open("https://example.com");
browser.page.navigate("https://example.org/results", 60000);

// Page scope: all operations below stay in this page.
Consider page be browser.page;
page.load("https://example.net", 60000);
page.navigate("https://example.org", 60000);
page.goBack();
page.goNext();
page.go(-1);
page.reload();

// Window scope: access the page's native JavaScript window and its objects.
page.window.document.title;
page.window.location.href;

// browser.page always resolves the currently displayed page.
```

The browser-facing convenience methods are synchronous. Their explicitly named `...Async()` counterparts are awaitable.

The shared browser-object API is available through Chrome, Edge, and Firefox. Full-history reset in `BrowserPage.Open()` currently requires the DevTools `Page.resetNavigationHistory` command, supported by Chrome and Edge; Firefox's current WebDriver BiDi session does not expose an equivalent operation and throws `NotSupportedException` rather than silently performing a partial reset. The default .NET host configuration selects Chrome; the selected driver is injected when constructing the browser provider:

- `browser.open(url)` opens a new page and returns its `BrowserPage`.
- `browser.page.navigate(url, timeout)` and `browser.page.load(url, timeout)` navigate the currently active page and return that same page.
- `browser.page` resolves the currently displayed `BrowserPage`. Its shared navigation methods (`Open`, `Load`, `Navigate`, `Go`, `Reload`, `GoBack`, `GoNext`, `SetLocation`, `Locate`, and `Relocate`) all return the same page. `Open` clears the complete navigation history before navigating; `Load` navigates normally.
- `browser.page` also exposes `IsLoaded` for document readiness and `IsComplete` (an alias for `IsCompleted`) for the completion monitor, which waits for document readiness, tracked requests/resources, and a quiet DOM interval. `browser.WaitToComplete` controls whether navigation waits for this additional completion state.
- Its `load`, `navigate`, `go`, `goBack`, `goNext`, `reload`, `setLocation`, `locate`, and `relocate` methods stay within that page.
- `browser.window` is a live dynamic proxy for the active page's native JavaScript `window`. Native properties, nested objects, array-like indexing, assignments, and method calls are forwarded through the selected browser protocol. Because `Browser` inherits `BrowserPage`, page methods such as `browser.navigate()`, `browser.execute()`, `browser.evaluate()`, `browser.openFiles()`, and `browser.saveFile()` are also available directly on `browser`.
- `go(url, timeout)` navigates to an address; `go(delta)` moves through the page's history. These are browser.page operations, not members of the native `window` object.
- `browser.open(url)` opens a new page and returns `BrowserPage`; `browser.page.open(url)` navigates the same page after clearing its complete history; `browser.close()` closes the browser instance.
- `browser.page.close()` closes the owning page and refreshes the current-page reference; `browser.window.close()` is the native JavaScript method; `browser.close()` closes the browser instance.
- `browser.pages` returns the `BrowserPages` collection directly; each item is a `BrowserPage` handle. `browser.pages.get(id)` retrieves a page by ID.
- `page.window` is the page's top-level JavaScript window. `page.windows` refreshes and returns a `BrowserWindows` collection of child-frame `BrowserWindow` handles; the collection has `Collection<BrowserWindow>` / `IList<BrowserWindow>` semantics and exposes `Refresh()` and `RefreshAsync()`.
- `page.activate()` activates a page and updates the current-page reference.

### DEAL navigation commands and global state

The DEAL `load` and `go` commands are synchronous by default and update global navigation handlers before returning. Their `loadAsync` and `goAsync` counterparts return Promises and update the same handlers when navigation completes. Both forms refresh the global `page`, `window`, and `document` references to the browser's newly current page.

```deal
// The default load/go commands are synchronous.
const firstPage = load("https://example.com/");
Print(current);
Print(back);
Print(next);
Print(loaded);

const secondPage = go("https://example.org/");
const secondUrl = secondPage.url;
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

`BrowserPages` is itself the page collection (`List<BrowserPage>`); there is no separate page-info DTO. Each `BrowserPage` is a lightweight handle that resolves its page session only when a page operation or page-backed property is used.

The browser provider delegates common operations to a protocol-neutral browser session. Chromium-only services such as download behavior, permission overrides, and browser runtime information are optional capabilities; unsupported capabilities throw `NotSupportedException` rather than sending CDP commands to Firefox.

## 5. Synchronous properties and methods

Browser properties return values, not .NET `Task` objects. This includes properties such as:

```deal
Consider title be browser.window.document.title;
Consider url be browser.window.location.href;
Consider historyLength be browser.window.history.length;
Consider isOnline be browser.window.navigator.onLine;
Consider screenWidth be browser.window.screen.width;
Consider frameCount be browser.windows.length;
Consider pages be browser.pages;
```

The non-`Async` convenience methods are synchronous too:

```deal
Consider page be browser.open("https://example.com");
Consider heading be browser.window.document.querySelector("h1");
Consider allHeadings be browser.window.document.querySelectorAll("h1");

Consider stored be browser.window.localStorage.getItem("sample");
browser.window.localStorage.setItem("sample", "value");

Consider handles be browser.page.openFiles();
Consider file be handles[0].getFile();
Consider content be file.text();
```

The corresponding explicitly named `...Async()` methods remain asynchronous and return Tasks. Use them from JavaScript with `await` when asynchronous composition is desired. For example, `GetFileAsync()`, `ReadTextAsync()`, and `NavigateAsync()` remain awaitable; `GetFile()`, `Text()`, and `Navigate()` are synchronous convenience methods.

Synchronous calls that access the selected browser block the calling host thread until the operation completes. They are synchronous at the JavaScript-facing API boundary; they are not local, in-process DOM reads.

## 6. Fetch web resources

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

At the .NET layer, the transport types live in `MiMFa.Net.Transfers` (`Transfer` and `TransferRequest`), separately from the browser provider in `MiMFa.Net.Browsers`. The shared address `Router` remains in `MiMFa.Net`. The DEAL `fetch()` function uses this transport internally.

The ClearScript V8 host must enable `V8ScriptEngineFlags.EnableTaskPromiseConversion` so explicitly asynchronous .NET Task results can be awaited from JavaScript.

## 7. Work with local files

Browser navigation, Fetch, the legacy `Send` helper, and module resolution share the configured `Router`:

```deal
browser.page.load("./SAMPLE.md");

Consider response be fetch("./SAMPLE.md");
Consider html be response.text();
```

Configure the base directory from the .NET host when needed:

```csharp
engine.Resource.CurrentDirectory = @"D:\Projects\MyScraper";
engine.RootAddress = "https://example.com/app/";
```

The selected browser loads local files through `file://` and applies its normal security restrictions. Host Fetch supports local-file `GET` and `HEAD` requests. Local file reads do not use HTTP cookies or HTTP request headers.

## 8. File System Access API

The browser's native file pickers are exposed through `browser.page.openFiles()` and `browser.page.saveFile()` when supported by the selected browser and security context. Their non-`Async` forms return file handles synchronously:

```deal
Consider handles be browser.page.openFiles();
Consider selectedFile be handles[0].getFile();
Consider selectedText be selectedFile.text();

Consider saveHandle be browser.page.saveFile("{\"suggestedName\":\"deal-output.txt\"}");
saveHandle.writeText("Created through DEAL.JS.");
```

The explicit asynchronous counterparts remain available as `OpenFilesAsync()`, `SaveFileAsync()`, `GetFileAsync()`, `ReadTextAsync()`, and `WriteTextAsync()`. The browser enforces its secure-context, permission, and transient-user-activation requirements. Dispose remote file handles when they are no longer needed.

## 9. Current-page tracking

The provider does not assume that the first item returned by a browser protocol is active. Reading `browser.page` resolves the page the selected browser currently displays. Chromium uses CDP and Firefox uses WebDriver BiDi; both resolve the visible page through `document.visibilityState`. This also tracks page switches performed directly in the browser UI.

After `browser.page.close()` closes the current page, the provider waits for the browsing context to disappear, identifies the remaining visible page, and updates its current-page reference. If the browser is minimized and no visible page is reported, it falls back to an adjacent page. Closing the last page creates a replacement blank page so the browser remains available.

## 10. Built-in collection instructions

`select` and `collect` are built-in DEAL **Start instructions**, handled through the same tokenizer, parser, and assembler pipeline as other start instructions such as `will`. They are not registered as function keywords. The assembler translates them into calls to the shared `Select.select` and `Select.collect` helpers in the core runtime. Ordinary use does not require importing the optional `deal/query` selector library.

`by` is the core invocation instruction. The core operators module reserves `on`, `to`, `from`, `into`, and `that` as direct aliases of `by`. The tokenizer rewrites these words before parsing, including in other instructions that use them as grammatical separators. Thus `select ... from ...`, `insert ... into ...`, and `delete ... from ...` retain their user-facing syntax while the compiler internally handles `by`.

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

Bare identifiers before `from` are compiled as property-name strings. `AS` assigns an output key while retaining the original property as the source field (for example, `select Name as Person, Language as Dialect from people`). The expression after `from` remains the source argument; internally, the `from` delimiter has already been normalized to `by`. Quoted selectors and the existing array, object-mapping, and function projection forms remain supported.

`distinct` without `by` removes repeated values. `distinct by Name, Language` keeps the first record for each combination of those property values. The optional `select all`, `select any`, and `select one` selector extensions remain available from `deal/query/select`.

## 10.1. Selector commands

Load the selector commands with `Use /deal/query;`. They work with DOM documents/elements and ordinary data collections. Browser remote `NodeList` and `HTMLCollection` values are handled through their `length` and numeric indexes, without relying on `Symbol.iterator`.

```deal
Use /deal/core;
Use /deal/web;
Use /deal/query;
Use /deal/query/select;

Consider page be browser.open("https://example.com");
Consider headings be all ("h1, h2, h3" from page.window.document);
Consider firstHeading be one ("h1" from page.window.document);
Consider nextLink be any ("a#next" from page.window.document);

Consider people be [
    { Name: "Ada", Profile: { City: "London" } },
    { Name: "Grace", Profile: { City: "New York" } }
];
Consider names be all ("Name" from people);
Consider cities be all (["Profile", "City"] from people);
Consider active be all ({ Active: true } from people);
Consider projected be select Name, Profile from people;
```

`all` returns an array of matches. `one` returns the first match or `null`. `any` returns a scalar only when exactly one match exists; zero or multiple matches remain arrays. Selectors support CSS, XPath, regular expressions, property names, nested path arrays, numeric indexes, nested partial-object predicates, regular-expression matching, and function predicates. The built-in `select` instruction projects record fields independently of the optional selector commands.


## Declaration accessibility

DEAL accessibility modifiers are declaration modifiers. They select the JavaScript assignment target; they are not emitted as JavaScript keywords and do not leave stray words such as `Public` or `Internal` in the generated output.

| Modifier | JavaScript target |
|---|---|
| `Public` | `globalThis.name` |
| `Internal` | `global.name` |
| `Protected` | `name` |
| `Private` | `this.name` |

The default depends on the declaration category:

- **Commands and actions** default to `Internal`, so an unqualified `Command` or `# action` is assigned to `global.name`.
- **Other definitions** default to `Private`, so a named `function` and a free `Consider name be value` definition are assigned to `this.name`.
- An explicit modifier overrides the default for that declaration only. The next declaration returns to its own default.
- Namespace-qualified names retain their namespace after the selected target, for example `global.name.space.item`, `globalThis.name.space.item`, `name.space.item`, or `this.name.space.item`.
- Explicit JavaScript `let`, `const`, and `var` declarations keep their normal lexical/declaration semantics; accessibility applies to free DEAL definitions that do not request one of those declaration forms.

```deal
// Commands and actions default to Internal.
Command defaultCommand(value = 0) => value + 1;
Internal command internalCommand(value = 0) => value + 2;
Public command publicCommand(value = 0) => value + 3;
Protected command protectedCommand(value = 0) => value + 4;
Private command privateCommand(value = 0) => value + 5;

Command async * defaultGenerator(value = 0) => value + 1;
Public async * command publicGenerator(value = 0) => value + 3;
Command async * name.space.defaultGenerator(value = 0) => value + 1;

// Other definitions default to Private.
function defaultFunction(value = 0) => value + 1;
Public function publicFunction(value = 0) => value + 2;
Internal function internalFunction(value = 0) => value + 3;
Protected function protectedFunction(value = 0) => value + 4;
Private function privateFunction(value = 0) => value + 5;

Consider defaultValue be 1;
Public consider publicValue be 2;
Internal consider internalValue be 3;
Protected consider protectedValue be 4;
Private consider privateValue be 5;

// Action commands default to Internal, and execute immediately.
# defaultAction actionCount = actionCount + 1;
Public # publicAction actionCount = actionCount + 1;
Internal # internalAction actionCount = actionCount + 1;
Protected # protectedAction actionCount = actionCount + 1;
Private # privateAction actionCount = actionCount + 1;
```

For example, the default command `Command defaultCommand(...)` becomes an assignment to `global.defaultCommand`; the default function `function defaultFunction(...)` becomes `this.defaultFunction = function (...)`; and the default free definition `Consider defaultValue be 1` becomes `this.defaultValue = 1`. Named functions are emitted as anonymous function expressions on the selected target, while their original names remain available to DEAL's command/keyword metadata.

`global` is the parameter passed to the complete-file wrapper and refers to `globalThis` in the normal DEAL runtime. The distinction between `global` and `globalThis` is retained in generated code because it expresses the selected accessibility explicitly, even though both refer to the same host global object in the standard wrapper.

The exhaustive compiler regression matrix and the executable runtime checks live in `test/CompilerRegressionTests.cs` and `test/runtimes/Commands-and-Reserves.djs`.

## 11. Runnable samples and compiler tests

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


## Template literals and complete-file boundaries

Template literals preserve JavaScript interpolation while allowing the expression inside `${...}` to pass through the DEAL compiler. The expression is compiled as a fragment; it must not receive a second async wrapper or a statement-ending semicolon.

```deal
Use /deal/core;

function describe(value, suffix = "!") => value + suffix;

const name = "DEAL";
const message = `Hello ${name}; ${describe by name, suffix: " is ready."}`;

if (message !== "Hello DEAL; DEAL is ready.")
    throw new Error("Template interpolation did not preserve the expression result.");

// Keep a final line comment here to exercise the generated wrapper boundary.
```

A complete `.djs` or `.deal` file is compiled with the global execution wrapper. The wrapper closes on a separate line so a final `//` comment cannot swallow it. Template substitutions alone use the fragment path. The distinction is intentional: imports are complete modules, while substitutions are expressions.


## Module directory attachments

A local module folder can use `+` and `-` filename prefixes to control loading:

```text
modules/
  +setup.djs       // loaded automatically before a sibling module
  records.djs      // requested module
  -experimental.djs // skipped by recursive folder loading
```

```deal
Use ./modules/records; // loads +setup.djs first, then records.djs
Use ./modules/;        // loads folder contents except -prefixed entries
Use ./modules/-experimental; // explicit import is still allowed
```

The `+` and `-` markers apply to local directory loading. They do not change HTTP(S) URL resolution.

## Mutation instructions

The standalone [mutation sample](samples/Mutation-Commands.djs) demonstrates the optional `by` separator, array and object targets, File records, WHERE predicates, nested-array cleanup, and the distinction between DEAL collection deletion and native JavaScript `delete`. The same cases are exercised by `test/runtimes/Mutation-Commands.djs`; the compiler regression suite checks that the built-in instructions compile to their corresponding runtime calls.
