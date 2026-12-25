// Named and mixed argument runtime/compiler smoke test.
// Run through the DEAL test host after compiling this branch.
use /deal/core;
{
    let _test_name = local.name(".");
    log.subject(`${_test_name} SMOKE TEST!`);
    
    function sum(a, b = 10, c = 20) => a + b + c;

    const sumEntry = application.Engine.GetKeyword("sum");
    const sumMetadata = sumEntry ? sumEntry.MetaData : null;
    const hasParameters = sumMetadata ? sumMetadata.ContainsKey("parameters") : false;
    const sumParameters = hasParameters ? sumMetadata.Item("parameters") : null;
    const sumParameterCount = sumParameters ? sumParameters.Count : 0;
    const secondParameter = sumParameterCount > 1 ? sumParameters.Item(1) : null;
    if (!secondParameter ||
        sumParameterCount !== 3 ||
        secondParameter.Item("name") !== "b" ||
        secondParameter.Item("default") !== 10)
        throw new Error("Assembler did not register the function parameter metadata.");

    if (application.Engine.GetKeyword("Sum") !== null)
        throw new Error("Function keyword lookup must remain case-sensitive.");

    if (sum(2, 1, 4) !== 7) throw new Error("Positional calls must remain unchanged.");

    if (sum(true ? 2 : 3, 1, 4) !== 7) throw new Error("A ternary expression must remain an ordinary positional argument.");

    if (sum(a: 2, c: 4) !== 16) throw new Error("Named arguments or metadata lookup failed.");

    // ClearScript can expose host callables without a usable Function.name.
    // Passing the compiler-known callable name must still resolve its signature.
    const unnamedSum = function (a, b = 10, c = 20) { return a + b + c; };
    Object.defineProperty(unnamedSum, "name", { value: "" });
    if (DEAL.invoke(unnamedSum, { a: 2, c: 4 }, undefined, "sum") !== 16)
        throw new Error("Explicit callable metadata name was not used when Function.name was empty.");

    if (sum(2, c: 4) !== 16) throw new Error("Mixed positional/named arguments failed.");

    function echo(value) => value;

    if (echo(value: undefined) !== undefined) throw new Error("An explicitly supplied undefined value was not preserved.");

    // BY starts an invocation without requiring parentheses. Positional and named
    // arguments share the same DEAL.invoke normalization as parenthesized calls.
    function join(value, path = "") => value + path;
    if ((join by "data", path: "/test") !== "data/test" ||
        (join on "data", path: "/test") !== "data/test" ||
        (join to "data", path: "/test") !== "data/test" ||
        (join from "data", path: "/test") !== "data/test" ||
        (join into "data", path: "/test") !== "data/test" ||
        (join that "data", path: "/test") !== "data/test")
        throw new Error("A supported invocation preposition did not compile positional and named arguments into the same callable invocation.");

    class ByInstructionFile {
        constructor(path, encoding) {
            this.path = path;
            this.encoding = encoding;
            this.cleared = false;
        }
        clear() { this.cleared = true; }
    }

    const byFile = new ByInstructionFile by "/test", "utf8";
    const onFile = new ByInstructionFile on "/on", "utf8";
    const toFile = new ByInstructionFile to "/to", "utf8";
    const fromFile = new ByInstructionFile from "/from", "utf8";
    const intoFile = new ByInstructionFile into "/into", "utf8";
    const thatFile = new ByInstructionFile that "/that", "utf8";
    if (byFile.path !== "/test" || byFile.encoding !== "utf8" ||
        onFile.path !== "/on" || toFile.path !== "/to" ||
        fromFile.path !== "/from" || intoFile.path !== "/into" ||
        thatFile.path !== "/that")
        throw new Error("An invocation preposition did not compile constructor arguments correctly.");

    byFile clear by;
    if (!byFile.cleared)
        throw new Error("BY did not compile an empty method invocation correctly.");

    function addToReceiver(a, b = 10, c = 20) => this.value + a + b + c;

    const subject = { value: 10, add: addToReceiver};

    if (subject.add !== addToReceiver) throw new Error("A function-valued object property was invoked instead of preserving its reference.");

    if (subject.add(2, c: 4) !== 26) throw new Error("Object method receiver was not preserved.");

    // A namespace object may be supplied as the metadata hint by a host-bound call.
    // It must not be treated as a string, and the declared function name remains a
    // valid fallback for resolving the registered parameter signature.
    if (DEAL.invoke(addToReceiver, { a: 2, c: 4 }, subject, subject) !== 26)
        throw new Error("A namespace-object metadata hint was not handled safely.");

    const outer = { inner: subject };
    if (outer.inner.add(2, c: 4) !== 26) throw new Error("A nested object method receiver was not preserved.");

    const h = { j: { k: subject } };
    if (h j k add(2, c: 4) !== 26) throw new Error("A whitespace-qualified object method receiver was not preserved.");

    command sumCommand(a, b = 5) => a + b;

    if (sumCommand(a: 2) !== 7) throw new Error("Function-command metadata lookup failed.");

    // Namespace-qualified commands must register their parameter metadata too.
    command NamespaceTest = {};
    command NamespaceTest.files(paths, title = "default") => title;
    const namespaceEntry = application.Engine.GetKeywordOrCommand("NamespaceTest", "files");
    const namespaceMetadata = namespaceEntry ? namespaceEntry.MetaData : null;
    if (!namespaceMetadata || !namespaceMetadata.ContainsKey("parameters"))
        throw new Error("Namespace-qualified command metadata was not registered.");
    if (NamespaceTest.files([], title: "named") !== "named")
        throw new Error("Named arguments failed for a namespace-qualified command.");

    log.success(`${_test_name} smoke test is done successfully!`);
}