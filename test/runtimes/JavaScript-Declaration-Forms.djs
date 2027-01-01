// Isolate declaration syntax and initializer expressions that can be misqualified.
use /deal/core;

private open = "outer open";
private index = 99;
private quote = "outer quote";

const open = "call(value)".indexOf("(");
let index = 0, quote = "", escaped = false;
var records = [], values = [1, 2, 3];

if (open !== 4 || index !== 0 || quote !== "" || escaped !== false)
    throw new Error("A declaration initializer or a later declarator was rewritten.");

if (records.length !== 0 || values.length !== 3)
    throw new Error("A var declaration was not preserved as a JavaScript lexical binding.");

