# DEAL.JS compiler and runtime tests

This directory contains compiler fixtures and focused host smoke tests.

- `inputs/` — DEAL and mixed JavaScript/DEAL source fixtures.
- `expects/` — expected JavaScript snapshots for compiler comparisons.
- `outputs/` — generated JavaScript snapshots produced by the test helper.
- `runtimes/` — executable DEAL smoke tests for browser-object access and named/mixed function arguments.
- `CompilerRegressionTests.csproj` — the .NET regression runner for compiler fixtures and resource-address checks.

## Run the compiler regression suite

From the repository root:

```sh
dotnet run --project test/CompilerRegressionTests.csproj --configuration Release
```

The runner compiles the source fixtures and compares their generated output with the matching expected snapshots in `expects/`. When a compiler change intentionally alters generated JavaScript, review the generated files in `outputs/` and refresh the corresponding expected snapshots; do not update snapshots merely to hide a semantic regression. It also checks the shared resource-address contract, including application-root, working-directory, source-relative, home-relative, drive, UNC, and explicit file-URI forms, plus HTTP(S) URI resolution, nested module imports, browser local-path conversion to file URIs, and unchanged data URLs.

## Use the DEAL test helper

The interactive helper is loaded from the application root:

```deal
Use /test;

Test "DEAL-Stress-Test";
Test.compare "DEAL-Stress-Test";
```

It reads from `/test/inputs/`, writes generated output to `/test/outputs/`, and compares against `/test/expects/`. Keep paths lowercase so the helper works on case-sensitive filesystems.

## Runtime smoke tests

- `runtimes/Browser-Object-Model-Smoke-Test.djs` — the unified `BrowserPage` API, native window/document access, nested object references, indexed access, method invocation, dynamic property assignment, document readiness/completion properties, and cleanup. Run in a ClearScript host with a configured browser provider.
- `runtimes/Named-Mixed-Arguments-Smoke-Test.djs` — positional, named, and mixed arguments, defaults, metadata lookup, namespace-qualified commands, method receiver preservation, and the `by` instruction for function calls, constructors, and empty method calls, including suffix-method calls. Run through the DEAL host after compiling the current branch.

These host smoke tests are intentionally DEAL-first. JavaScript remains embedded only where the test must exercise ordinary JavaScript semantics or host interop.

## Test boundaries

The compiler regression project does not claim to validate a live browser, external network service, or third-party driver. Run browser smoke tests with the required browser provider and driver installed. Keep generated files in `outputs/`; update `expects/` only when an intentional compiler change has been reviewed.
