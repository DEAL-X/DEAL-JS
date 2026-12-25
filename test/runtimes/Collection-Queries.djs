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

        const secondPerson = one (1 from people);
        const negativeIndex = all (-1 from people);
        const activeByFunction = all ((person) => person.Active from people);
        if (secondPerson.Name !== "Grace" || negativeIndex.length !== 1 ||
            negativeIndex[0].Name !== "Ada" || activeByFunction.length !== 2)
            throw new Error("Numeric-index or function-predicate selectors failed.");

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

        const queryRecords = [
            { a: 2, b: 22, c: 230 },
            { a: 1, b: 23, c: 301 },
            { a: 1, b: 21, c: 130 },
            { a: 4, b: 24, c: 140 }
        ];
        const middleValues = queryRecords order by a des, b asc, limit 2, 1;
        const expectedMiddle = [
            { a: 2, b: 22, c: 230 },
            { a: 1, b: 21, c: 130 }
        ];
        const filteredAndPaged = queryRecords where a is 1 and b > 2, order by b, limit 1;
        const largeValues = [7, 5, 1, 3, 6, 5, 9, 1] where > 5;
        if (JSON.stringify(middleValues) !== JSON.stringify(expectedMiddle) ||
            filteredAndPaged.length !== 1 || filteredAndPaged[0].b !== 21 ||
            JSON.stringify(largeValues) !== JSON.stringify([7, 6, 9]))
            throw new Error("WHERE, ORDER BY, or LIMIT query instructions failed.");

        const regexNames = all (/Ada/ from names);
        if (regexNames.length !== 2)
            throw new Error("Regular-expression selectors failed.");

        const summary = collect({ Category: "people" }, { Count: people.length });
        if (summary.Category !== "people" || summary.Count !== 3)
            throw new Error("COLLECT did not merge object properties.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    }
}
