// Runtime regression: all accessibility variants remain registered and resolve by precedence.
use /deal/core;
internal x = "X";
public a = 4;
internal a = 40;
protected a = 400;
private a = 4000;

a = 40000;

public function b() => a;
public function c() => global.a;
public function d() => x;

const aVal = a + 1;
let bVal = b() + 1;
var cVal = c() + 1;
dVal = d() + 1;

if (aVal !== 40001)
    throw new Error("Unqualified variable lookup did not select the private definition.");
if (bVal !== 40001)
    throw new Error("A function body did not resolve the private definition.");
if (cVal !== 41)
    throw new Error("An explicitly qualified global reference was changed.");
if (dVal !== "X1")
    throw new Error("An unqualified internal reference did not resolve to global.x.");

private records = "private records";
private values = "private values";

public function localBindings() {
    let records = [];
    let values = [];
    records.push("record");
    values.push("value");
    return records.length + values.length;
}

if (localBindings() !== 2)
    throw new Error("Local let bindings did not shadow private namespace symbols.");
