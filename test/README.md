# DEAL.JS compiler and runtime tests

This directory contains compiler fixtures and focused host smoke tests.

- `inputs/` — DEAL and mixed JavaScript/DEAL source fixtures.
- `expects/` — expected JavaScript snapshots for compiler comparisons.
- `outputs/` — generated JavaScript snapshots produced by the test helper.
- `runtimes/` — independent DEAL-first runtime tests for language syntax, data helpers, collection queries and mutations, files, Fetch, DOM actions, browser navigation, browser-object access, named/mixed arguments, and encryption.
- `CompilerRegressionTests.csproj` — the .NET regression runner for compiler fixtures, resource-address checks, and compilation of every DEAL runtime test source.

## Run the compiler regression suite

From the repository root:

```sh
dotnet run --project test/CompilerRegressionTests.csproj --configuration Release
```

To intentionally refresh all compiler snapshots after reviewing a compiler change, run:

```sh
dotnet run --project test/CompilerRegressionTests.csproj --configuration Release -- --update-expects
```

This compiles every fixture first and writes only successfully generated output to the matching file in `expects/`. It does not suppress compiler or runtime-source errors.

The runner compiles the source fixtures and compares their generated output with the matching expected snapshots in `expects/`. Focused compiler regressions also verify automatic return of a final top-level expression, preservation of explicit outer returns, nested function/method/arrow return scopes, and safe handling of declarations and control-flow blocks. When a compiler change intentionally alters generated JavaScript, review the generated files in `outputs/` and refresh the corresponding expected snapshots; do not update snapshots merely to hide a semantic regression. It also checks the shared resource-address contract, including application-root, working-directory, source-relative, home-relative, drive, UNC, and explicit file-URI forms, plus HTTP(S) URI resolution, nested module imports, emitted module code (including cached and nested modules in dependency order), `+` attachment loading, `-` folder exclusions, browser local-path conversion to file URIs, and unchanged data URLs.

## Use the DEAL test helper

The interactive helper is loaded from the application root:

```deal
Use /test;

Test "DEAL-Stress-Test";
Test.compare "DEAL-Stress-Test";
```

It reads from `/test/inputs/`, writes generated output to `/test/outputs/`, and compares against `/test/expects/`. Keep paths lowercase so the helper works on case-sensitive filesystems.

## Runtime tests

The `runtimes/` directory currently contains 20 separate executable `.djs` tests. Run `test/runtimes/..djs` in the DEAL Console and select `0` (`ALL ITEMS`) to execute the suite. The shared folder handler sorts files in natural-name order and continues after an individual test throws, so later tests still run. Each test identifies itself, logs its own start and success, reports a descriptive failure, and cleans up temporary resources.

| Runtime test | Coverage |
|---|---|
| `Core-Language.djs` | `Consider`, `For each`, logical aliases, functions, commands, classes, constructors, and exception handling. |
| `Compiler-Output-Boundaries.djs` | Complete-file global wrapper, template-literal expressions (including `by` calls), and safe trailing line comments. |
| `Commands-and-Reserves.djs` | All five accessibility targets for commands, async generators, object-qualified commands, command objects, action commands, ordinary functions, and free `Consider` definitions; command/action Internal defaults; other-definition Private defaults; one-declaration modifier scope; and reserve/delegation behavior. |
| `Named-Mixed-Arguments.djs` | Positional, named, and mixed arguments; defaults; metadata; object-qualified calls; receiver preservation; `by` and its aliases. |
| `Data-Operations.djs` | `Make` and `Array` conversions, matrices, bytes/Base64, numeric and string normalization, and object helpers. |
| `Collection-Queries.djs` | `select`, `collect`, `distinct by`, `where`, `order by`, `limit`, and `all`, `any`, `one` over records, nested paths, and regular expressions. |
| `Mutation-Commands.djs` | Optional `by` target separators; array/object/File INSERT and UPDATE; WHERE-filtered DELETE; nested-array cleanup via `undefined`; in-place array identity; and native one-operand JavaScript `delete`. |
| `File-Resources.djs` | `File`, `Temporary`, and `Local` creation, reading, writing, line/record operations, searching, and cleanup. |
| `Fetch-Request-Response.djs` | `Headers`, `Request`, `Response`, body-use rules, byte decoding, and abort signals. |
| `Send-Request-Preparation.djs` | Legacy `Send` GET query encoding, JSON bodies, and custom-method tunneling without network I/O. |
| `Fetch-Transport.djs` | Synchronous Fetch GET/HEAD transport against a temporary local file, without an external network dependency. |
| `Fetch-Async-Transport.djs` | Promise-based `fetchAsync` against a temporary local file, with settlement cleanup. |
| `Async-Workflows.djs` | `WILL` Promise continuations and `STAY` waiting for a host .NET Task. |
| `Web-Elements-Actions.djs` | DOM-backed selectors, `Elements` conversion, event dispatch, and click/focus/input/change actions. |
| `Browser-Object-Model.djs` | Native `window`/`document` proxy access, nested properties, indexed collections, assignments, and page cleanup. |
| `Browser-Navigation.djs` | `BrowserPage` lifecycle, `BrowserPages` and `BrowserWindows`, activation, readiness properties, and chainable navigation. |
| `File-Encryption.djs` | File encryption/decryption through the ClearScript cryptography host. Requires ExtendedHostFunctions exposed as `host`. |

The .NET regression runner compiles every `.djs` runtime test source on each CI run. This catches syntax and module-loading errors without requiring a browser to launch. Execute the files through the DEAL Console runtime handler to test host behavior.

These host smoke tests are intentionally DEAL-first. JavaScript remains embedded only where a test must exercise ordinary JavaScript semantics or host interop.


The compiler regression harness checks every accessibility target in generated JavaScript. The runtime test exercises the same matrix through the DEAL host: commands and actions default to Internal (`global`), while ordinary named functions and free `Consider` definitions default to Private (`this`). Explicit `Public`, `Internal`, `Protected`, and `Private` modifiers override only the immediately following declaration. Dotted object-member forms and async-generator commands are included.

## Test boundaries

The compiler regression project does not claim to validate a live browser, external network service, or third-party driver. Run browser smoke tests with the required browser provider and driver installed. Keep generated files in `outputs/`; update `expects/` only when an intentional compiler change has been reviewed.

Browser file pickers, downloads, and permission prompts require interactive host/driver behavior and remain outside the unattended runtime suite.


The compiler regression checks distinguish complete-file compilation from expression-fragment compilation. Every accepted top-level source retains the `(async function(global) { ... })(globalThis)` wrapper, including imported modules; only template-literal substitutions use the fragment path. The runtime boundary test is deliberately written with a final line comment so the generated closing wrapper must remain syntactically reachable.


### Refresh expected snapshots through GitHub Actions

Open the [Build and test DEAL.JS Engine workflow](https://github.com/DEAL-X/DEAL-JS/actions/workflows/build.yml), select the `development` branch, choose **Run workflow**, and enable `refresh_snapshots`. The workflow compiles all fixtures, writes the generated outputs to `expects/`, runs the normal comparison again, and commits the refreshed snapshots only if verification succeeds. The ordinary push and pull-request workflow continues to compare snapshots without modifying them.
