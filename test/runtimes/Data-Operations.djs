// Data runtime test: Make conversions, byte/base64 helpers, normalization, and object operations.
use /deal/make;
use /deal/data/array;
use /deal/data/object;

{
    const _test_name = local.name(".");
    log.subject(`${_test_name} RUNTIME TEST STARTED!`);

    try {
        const values = Make.array(7);
        if (values.length !== 1 || values[0] !== 7)
            throw new Error("Make.array did not wrap a scalar value.");

        if (Make.string({ value: "converted" }) !== "converted" ||
            Make.string({ Name: "Ada" }) !== '{"Name":"Ada"}')
            throw new Error("Make.string did not convert object values consistently.");

        const forced = Make.arrayForce("DEAL");
        if (forced.length !== 1 || forced[0] !== "DEAL")
            throw new Error("Make.arrayForce did not preserve a string as one value.");

        const matrix = Make.matrix([
            { Name: "Ada", Language: "Analytical Engine" },
            { Name: "Grace", Language: "COBOL" }
        ]);
        if (matrix.length !== 3 || matrix[0][0] !== "Name" || matrix[2][1] !== "COBOL")
            throw new Error("Make.matrix did not convert object records into a header-based matrix.");

        const bytes = Make.uint8Array("DEAL");
        const encoded = Make.base64FromBytes(bytes);
        const decoded = Make.textFromBytes(Make.bytesFromBase64(encoded));
        if (decoded !== "DEAL")
            throw new Error("UTF-8 and Base64 conversion did not round-trip.");

        if (Make.int("42") !== 42 || Make.float("2.5") !== 2.5)
            throw new Error("Numeric conversion helpers failed.");

        const parsedIntegers = Array.parseInt(["4", "5", "6"]);
        if (parsedIntegers.length !== 3 || parsedIntegers[0] !== 4 || parsedIntegers[2] !== 6)
            throw new Error("Array.parseInt did not convert a nested collection.");

        const distinctValues = Array.distinct([1, 1, 2, 2, 3]);
        if (distinctValues.length !== 3 || Array.count([1, 2, 3]) !== 3)
            throw new Error("Array.distinct or Array.count failed.");

        if (Make.normal("  DEAL   JS  ", "NFKCTB") !== "DEAL JS" ||
            Make.normal("A B\\tC", "b") !== "ABC" ||
            Make.normal("A B\\nC", "t", "-") !== "A-B-C" ||
            Make.normal("  A\\tB  \\n C  ", "T") !== "A B\\nC" ||
            Make.normal("A-1 B_2", "w") !== "- " ||
            Make.normal("A-1 B_2", "W") !== "A1B_2" ||
            Make.normal("A1 B2", "v") !== "A B" ||
            Make.normal("A1 B2", "V") !== "12")
            throw new Error("Make.normal whitespace, word, or digit transformations failed.");

        const record = { Name: "Ada", Age: 37, Profile: { City: "London" } };
        if (record.get("Profile.City") !== "London" || !record.has("Age"))
            throw new Error("Object nested get/has helpers failed.");

        record.set("Profile.Country", "UK");
        if (record.get("Profile.Country") !== "UK")
            throw new Error("Object nested set helper failed.");

        const mapped = record.map((value, key) => key === "Age" ? value + 1 : value);
        if (mapped.Age !== 38 || record.Age !== 37)
            throw new Error("Object map must return a transformed copy.");

        const picked = record.pick(["Name", "Age"]);
        const omitted = record.omit(["Age"]);
        if (picked.Name !== "Ada" || picked.Profile !== undefined || omitted.Age !== undefined)
            throw new Error("Object pick/omit helpers failed.");

        if (record.clone().Name !== "Ada" || !record.hasValue(37))
            throw new Error("Object clone/hasValue helpers failed.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    }
}
