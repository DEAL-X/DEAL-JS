// Runtime support for named and mixed function arguments.
// The Assembler stores each declared callable's signature in the Engine's
// dedicated FunctionKeywords/Commands MetaData entry. Function keywords preserve case.
class DEAL {
    static invoke(fn, args = [], receiver = undefined, functionNameHint = undefined) {
        if (typeof fn !== "function")
            throw new TypeError("DEAL.invoke expects a callable function.");

        const argumentMap = args == null ? {} : args;
        // Object methods can be registered under their qualified member path.
        // Host-bound methods may not expose Function.name, so keep the compiler hint.
        const callableName = typeof fn.name === "string" ? fn.name.replace(/^bound\s+/, "") : "";
        const functionName = (typeof functionNameHint === "string" ? functionNameHint : callableName).replace(/^bound\s+/, "");
        let entry = application.Engine && functionName
            ? application.Engine.GetKeywordOrCommand(...functionName.split("."))
            : null;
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
        // Recover simple formal parameter names when Engine metadata is unavailable.
        const inferParameters = callable => {
            let signature;
            try { signature = callable.toString(); }
            catch (_) { return []; }
            const arrow = signature.indexOf("=>");
            const open = signature.indexOf("(");
            let parameterText = "";
            if (open >= 0 && (arrow < 0 || open < arrow)) {
                let depth = 0, quote = "", escaped = false;
                for (let i = open; i < signature.length; i++) {
                    const character = signature[i];
                    if (quote) {
                        if (escaped) escaped = false;
                        else if (character === "\\") escaped = true;
                        else if (character === quote) quote = "";
                        continue;
                    }
                    if (character === "\"" || character === "'" || character.charCodeAt(0) === 96) { quote = character; continue; }
                    if (character === "(") depth++;
                    else if (character === ")" && --depth === 0) { parameterText = signature.slice(open + 1, i); break; }
                }
            } else if (arrow >= 0) parameterText = signature.slice(0, arrow).trim();
            else return [];
            return parameterText.split(",").map(parameter =>
                parameter.trim().replace(/^\.\.\./, "").split("=")[0].trim()
            ).filter(name => /^[A-Za-z_$][A-Za-z0-9_$]*$/.test(name)).map(name => ({ name }));
        };

        const storedParameters = readMetadata(metadata, "parameters");
        const parameterCount = storedParameters
            ? (storedParameters.length !== undefined ? storedParameters.length : storedParameters.Count)
            : 0;
        const parameters = [];
        for (let i = 0; i < parameterCount; i++)
            parameters.push(readCollectionItem(storedParameters, i));

        // Prefer the actual JavaScript callable signature when it is available.
        // Registered metadata can be incomplete for imported object-qualified commands;
        // using a partial list shifts later named parameters (for example, "unit").
        const inferredParameters = inferParameters(fn);
        if (inferredParameters.length > 0) {
            const metadataMatches = parameters.length === inferredParameters.length &&
                parameters.every((parameter, index) =>
                    readMetadata(parameter, "name") === inferredParameters[index].name);
            if (!metadataMatches) {
                parameters.length = 0;
                parameters.push(...inferredParameters);
            }
        }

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
