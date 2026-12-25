// Collection runtime test: SELECT/COLLECT/DISTINCT and all/any/one selectors.
use /deal/core;
use /deal/query;

{
    const _test_name = local.name(".");
    log.subject(`${_test_name} RUNTIME TEST STARTED!`);

    try {
        const people = [
            { Name: "Ada", Age: 37, Active: true, Profile: { City: "London" } },
            { Name: "Grace", Age: 40, Active: true, Profile: { City: "New York" } },
            { Name: "Ada", Age: 37, Active: false, Profile: { City: "London" } }
        ];

        const names = select Name from people;
        if (names.length !== 3 || names[0] !== "Ada" || names[2] !== "Ada")
            throw new Error("SELECT projection from a collection failed.");

        const renamed = select Name as Person, Age from people;
        if (renamed[0].Person !== "Ada" || renamed[0].Name !== undefined || renamed[1].Age !== 40)
            throw new Error("SELECT AS projection aliases failed.");

        const uniquePeople = people distinct by Name;
        if (uniquePeople.length !== 2 || uniquePeople[0].Name !== "Ada")
            throw new Error("DISTINCT BY did not retain the first record for each key.");

        const allNames = all ("Name" from people);
        if (allNames.length !== 3 || allNames[1] !== "Grace")
            throw new Error("ALL property selection failed.");

        const cities = all (["Profile", "City"] from people);
        if (cities.length !== 3 || cities[1] !== "New York")
            throw new Error("ALL nested-path selection failed.");

        const active = all ({ Active: true } from people);
        if (active.length !== 2)
            throw new Error("ALL partial-object matching failed.");

        const firstActive = one ({ Active: true } from people);
        if (firstActive == null || firstActive.Name !== "Ada")
            throw new Error("ONE did not return the first matching record.");

        const exactlyOne = any ({ Age: 40 } from people);
        if (exactlyOne == null || exactlyOne.Name !== "Grace")
            throw new Error("ANY did not return a scalar for exactly one match.");

        const several = any ({ Active: true } from people);
        if (!Array.isArray(several) || several.length !== 2)
            throw new Error("ANY did not return an array for multiple matches.");

        const summary = collect({ Category: "people" }, { Count: people.length });
        if (summary.Category !== "people" || summary.Count !== 3)
            throw new Error("COLLECT did not merge object properties.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    }
}
