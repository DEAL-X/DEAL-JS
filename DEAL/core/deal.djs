// Runtime support for named and mixed function arguments.
// The Assembler stores each declared callable's signature in the Engine's
// existing Keywords/Commands MetaData entry. No parallel metadata registry is used.
class DEAL {
    static invoke(fn, args = [], receiver = undefined, functionNameHint = undefined) {
        if (typeof fn !== "function")
            throw new TypeError("DEAL.invoke expects a callable function.");

        const argumentMap = args == null ? {} : args;
        // A namespace/receiver object can reach this parameter from host-bound
        // calls. Only accept an actual string as a metadata path; Function.name
        // is the safe fallback for methods whose receiver is an object.
        const callableName = typeof fn.name === "string"
            ? fn.name.replace(/^bound\s+/, "")
            : "";
        const functionName = (typeof functionNameHint === "string" ? functionNameHint : callableName)
            .replace(/^bound\s+/, "");
        let entry = application.Engine && functionName
            ? application.Engine.GetKeywordOrCommand(...functionName.split("."))
            : null;
        // Object methods can be called through arbitrary namespace objects
        // (for example outer.inner.add). Such receiver paths are not necessarily
        // registered Engine namespaces, while the declared function name is.
        if (!entry && application.Engine && callableName && callableName !== functionName)
            entry = application.Engine.GetKeywordOrCommand(...callableName.split("."));
        const metadata = entry ? entry.MetaData : null;
        // ClearScript exposes .NET Dictionary/List values through ContainsKey
        // and Item(...), not necessarily through JavaScript bracket indexing.
        // Keep the property/index fallbacks for ordinary JavaScript values.
        const readMetadata = (value, key) => {
            if (value == null) return undefined;
            const upperKey = key.charAt(0).toUpperCase() + key.slice(1);
            if (typeof value.ContainsKey === "function") {
                if (value.ContainsKey(key)) return value.Item(key);
                if (value.ContainsKey(upperKey)) return value.Item(upperKey);
                return undefined;
            }
            return value[key] !== undefined ? value[key]
                : value[upperKey] !== undefined ? value[upperKey]
                : undefined;
        };
        const readCollectionItem = (collection, index) => {
            if (collection == null) return undefined;
            if (typeof collection.Item === "function")
                return collection.Item(index);
            return collection[index];
        };
        const storedParameters = readMetadata(metadata, "parameters");
        const parameterCount = storedParameters
            ? (storedParameters.length !== undefined ? storedParameters.length : storedParameters.Count)
            : 0;
        const parameters = [];
        for (let i = 0; i < parameterCount; i++)
            parameters.push(readCollectionItem(storedParameters, i));

        const values = [];
        const assigned = new Set();
        for (const key of Object.keys(argumentMap)) {
            let index;
            if (/^(0|[1-9]\d*)$/.test(key)) {
                index = Number(key);
            } else {
                index = parameters.findIndex(parameter => readMetadata(parameter, "name") === key);
                if (index < 0)
                    throw new Error("Unknown named argument '" + key + "' for function '" + functionName + "'.");
            }
            if (assigned.has(index))
                throw new Error("Argument '" + key + "' assigns parameter " + index + " more than once.");
            values[index] = argumentMap[key];
            assigned.add(index);
        }

        // Unassigned slots remain undefined, allowing JavaScript's own default
        // parameter initializers to run exactly as they do for ordinary calls.
        return fn.apply(receiver, values);
    }
}
