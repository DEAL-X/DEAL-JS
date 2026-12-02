# Runtime tests

These are manual smoke-test scripts, not a standalone test framework. Run each `.djs` file through the DEAL.JS engine with `deal/web` available, a configured ClearScript V8 host, and the browser/Transfer services initialized.

- [Navigation-Handlers-Smoke-Test.djs](runtime/Navigation-Handlers-Smoke-Test.djs) checks `current`, `back`, `next`, `loaded`, and refreshed browser-object references across DEAL's `load` and `go` commands.
- [Browser-Navigation-Scope-Smoke-Test.djs](runtime/Browser-Navigation-Scope-Smoke-Test.djs) checks that browser-level navigation, current-tab navigation, and the tab's Window proxy preserve their documented scopes and argument forms.
- [Fetch-Handlers-Smoke-Test.djs](runtime/Fetch-Handlers-Smoke-Test.djs) checks that `fetched` changes on a successful response and resets after a rejected request.
- [Fetch-Command-Handlers-Smoke-Test.djs](runtime/Fetch-Command-Handlers-Smoke-Test.djs) exercises the unquoted-URL DEAL command form, the `then` data argument, and both `error` and `reason` in `otherwise`.

The navigation tests visit `example.com`, `example.org`, and `example.net`; the Fetch test needs outbound HTTPS access. A successful .NET build does not replace these runtime checks.
