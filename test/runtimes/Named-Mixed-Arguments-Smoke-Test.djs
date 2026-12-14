// Named and mixed argument runtime/compiler smoke test.
// Run through the DEAL test host after compiling this branch.
use deal/core;

function sum(a, b = 10, c = 20) {
    return a + b + c;
}

if (sum(2, 1, 4) !== 7)
    throw new Error("Positional calls must remain unchanged.");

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

if (subject.add(2, c: 4) !== 26)
    throw new Error("Object method receiver was not preserved.");
