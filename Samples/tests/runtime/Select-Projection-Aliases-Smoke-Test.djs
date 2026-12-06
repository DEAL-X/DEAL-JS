use deal/core;

// Regression coverage for built-in SELECT projection aliases.
// These tests deliberately avoid importing deal/select: SELECT is a core instruction.
const records = [
    { Name: "alpha.txt", Path: "./alpha.txt" },
    { Name: "beta.txt", Path: "./beta.txt" }
];

const withOneAlias = select Name, Path as PP from records;
if (withOneAlias.length !== 2 ||
    withOneAlias[0].Name !== "alpha.txt" ||
    withOneAlias[0].PP !== "./alpha.txt" ||
    withOneAlias[1].Name !== "beta.txt" ||
    withOneAlias[1].PP !== "./beta.txt")
    throw "SELECT failed to project a bare field and an aliased field";

const withAliases = select Name as File, Path as Address from records;
if (withAliases.length !== 2 ||
    withAliases[0].File !== "alpha.txt" ||
    withAliases[0].Address !== "./alpha.txt" ||
    withAliases[1].File !== "beta.txt" ||
    withAliases[1].Address !== "./beta.txt")
    throw "SELECT failed to project multiple aliased fields";

Print("SELECT projection alias tests passed");
