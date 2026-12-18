# Compiler and runtime tests

- inputs/ contains DEAL/JavaScript stress-test source files.
- expects/ contains the expected JavaScript output for compiler comparisons.
- outputs/ contains manually captured compiler output snapshots.
- runtimes/ contains focused smoke tests for browser drivers, the browser object model, native web integration, and direct JavaScript-to-.NET resource method binding.

## How to use

```deal
use /test;

test "Test-File-Name-Without-Extension";
```

The test helper compiles an input from Test/inputs/, writes the result to Test/outputs/, and can open the generated file for inspection. Use Test.compare(name) to compare it with the matching file in Test/expects/.

## Resource path conventions

Use `/test` for the application-root test helper and `/deal/...` for built-in DEAL modules. Keep `./` and `../` for dependencies relative to the current test source file. See the repository quick-start guide for the complete local/remote address table.

## Runtime smoke tests

- Browser-Driver-Smoke-Test.js — run separately with ChromeDriver, EdgeDriver, and FirefoxDriver. It covers tab creation, navigation, activation, closing, and current-tab resolution without relying on an external website.
- Browser-Object-Model-Smoke-Test.js — exercises native window/document access, nested object references, indexed access, method invocation, and dynamic property assignment through the shared proxy.
- Native-Web-Smoke-Test.js — exercises Fetch, local-file requests, browser navigation, abort handling, and request-body lifecycle.
- Resource-Interop-Smoke-Test.js and File-Module-Interop-Smoke-Test.djs — verify direct JavaScript array binding to the targeted resource APIs with ClearScript array conversion enabled, and verify sibling module loading from a directory import.
- Named-Mixed-Arguments-Smoke-Test.djs — verifies positional, named, mixed, and object-method calls, including default parameters and receiver preservation.

The Console sample compatibility test also executes `Sample/tutorials/16-Synchronous-Response-Body.djs` to verify synchronous `Response.json()`/`text()`, the Promise-returning `textAsync()` counterpart, and consumed-body errors.

The optional `deal/query/select` module retains its `Select` namespace for `select all`, `select any`, and `select one`; the base `select` and `collect` instructions are handled directly by the compiler.

It also executes `Sample/tutorials/05-Selection-and-Collections.djs` and `Sample/practicals/Collection-Processing.djs` to cover SELECT and COLLECT as built-in Start instructions (without importing `deal/query/select`), unquoted property names, nested SELECT expressions, COLLECT object construction, plain DISTINCT value de-duplication, and multi-key DISTINCT BY including a repeated key combination.

The collection-query regression samples `Sample/tutorials/17-Collection-Queries.djs` and `Sample/practicals/Collection-Query-Paging.djs` execute local scenarios for WHERE filtering, multi-key ORDER BY, LIMIT offset/count paging, and composition with SELECT/COLLECT. They intentionally avoid live article or scraped data.

## Compiler stress tests

For each stress test, compare generated JavaScript from inputs/ with the corresponding file in expects/. The outputs/ directory contains captured outputs and is intentionally separate from the expected snapshots.
