// Isolate JavaScript lexical bindings from DEAL accessibility-qualified names.
use /deal/core;

private open = "outer open";
private quote = "outer quote";
private escaped = "outer escaped";
private index = 99;
private records = "outer records";
private values = "outer values";

function inspectSignature(signature) {
    const open = signature.indexOf("(");
    let quote = "", escaped = false, index = 0;
    return open + quote.length + (escaped ? 1 : 0) + index;
}

function inspectCollections() {
    let records = [];
    const values = [];
    records.push("record");
    values.push("value");
    return records.length + values.length;
}

if (inspectSignature("call(value)") !== 4)
    throw new Error("A local const/let declaration was resolved as an outer DEAL symbol.");

if (inspectCollections() !== 2)
    throw new Error("Local declarations did not shadow private DEAL symbols.");

