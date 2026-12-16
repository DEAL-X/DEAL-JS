// Named and mixed argument runtime/compiler smoke test.
// Run through the DEAL test host after compiling this branch.
use deal/core;

function sum(a, b = 10, c = 20) {
    return a + b + c;
}

const sumEntry = application.Engine.GetKeywordOrCommand("sum");
const sumMetadata = sumEntry ? sumEntry.MetaData : null;
const sumParameters = sumMetadata ? (sumMetadata["parameters"] || sumMetadata.parameters) : null;
const sumParameterCount = sumParameters ? (sumParameters.length !== undefined ? sumParameters.length : sumParameters.Count) : 0;
if (!sumParameters || sumParameterCount !== 3 || sumParameters[1]["name"] !== "b" || sumParameters[1]["default"] !== 10)
    throw new Error("Assembler did not register the function parameter metadata.");

if (sum(2, 1, 4) !== 7)
    throw new Error("Positional calls must remain unchanged.");

if (sum(true ? 2 : 3, 1, 4) !== 16)
    throw new Error("A ternary colon was mistaken for a named argument.");

if (sum(a: 2, c: 4) !== 16)
    throw new Error("Named arguments or metadata lookup failed.");

if (sum(2, c: 4) !== 16)
    throw new Error("Mixed positional/named arguments failed.");

function echo(value) {
    return value;
}

if (echo(value: undefined) !== undefined)
    throw new Error("An explicitly supplied undefined value was not preserved.");

function addToReceiver(a, b = 10, c = 20) {
    return this.value + a + b + c;
}

const subject = {
    value: 10,
    add: addToReceiver
};

if (subject.add !== addToReceiver)
    throw new Error("A function-valued object property was invoked instead of preserving its reference.");

if (subject.add(2, c: 4) !== 26)
    throw new Error("Object method receiver was not preserved.");

const outer = { inner: subject };
if (outer.inner.add(2, c: 4) !== 26)
    throw new Error("A nested object method receiver was not preserved.");

const h = { j: { k: subject } };
if (h j k add(2, c: 4) !== 26)
    throw new Error("A whitespace-qualified object method receiver was not preserved.");

command sumCommand(a, b = 5) {
    return a + b;
}

if (sumCommand(a: 2) !== 7)
    throw new Error("Function-command metadata lookup failed.");
