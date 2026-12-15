// Runtime support for named and mixed function arguments.
class DEAL {

    // Resolve metadata from the DEAL Engine's existing Keywords collection.
    // The Assembler stores parameter metadata on the function/identifier keyword.
    static getFunctionMetaData(fn) {
        const engine = typeof application !== "undefined" ? application.Engine : null;
        if (!engine)
            throw new Error("The DEAL Engine is not available for function metadata lookup.");

        const name = fn && fn.name;
        if (!name)
            throw new TypeError("A named DEAL function is required for named arguments.");

        const keyword = engine.GetFunction(name) || engine.GetIdentifier(name);
        const leaf = keyword && keyword.FirstLeaf();
        const metadata = leaf && leaf.MetaData;

        if (!metadata || !Array.isArray(metadata.parameters))
            throw new TypeError("No DEAL parameter metadata was found for function '" + name + "'.");

        return metadata;
    }

    // Resolve a member and bind it with one evaluation of the receiver.
    // Preserve the member name so GetFunction can locate its Keywords entry.
    static bindMember(self, property) {
        if (self == null)
            throw new TypeError("DEAL.bindMember expects a non-null receiver.");

        const fn = self[property];
        if (typeof fn !== "function")
            throw new TypeError("DEAL.bindMember expects a function member.");

        const bound = fn.bind(self);
        Object.defineProperty(bound, "name", {
            value: String(property),
            configurable: true
        });
        return bound;
    }

    static invoke(fn, args = []) {
        if (typeof fn !== "function")
            throw new TypeError("DEAL.invoke expects a function.");

        // Positional calls do not require metadata.
        if (Array.isArray(args))
            return fn.apply(undefined, args);

        if (args === null || typeof args !== "object")
            throw new TypeError("DEAL.invoke arguments must be an array or an object.");

        const metadata = this.getFunctionMetaData(fn);
        const parameters = metadata.parameters;
        const values = new Array(parameters.length);
        const supplied = new Array(parameters.length).fill(false);
        const byName = new Map();

        parameters.forEach((parameter, index) => {
            if (!parameter || typeof parameter.name !== "string")
                throw new TypeError("Invalid parameter metadata at index " + index + ".");
            if (byName.has(parameter.name))
                throw new TypeError("Duplicate parameter name in DEAL metadata: " + parameter.name);
            byName.set(parameter.name, index);
        });

        for (const key of Object.keys(args)) {
            let index;
            if (/^(0|[1-9][0-9]*)$/.test(key)) {
                index = Number(key);
                if (index >= parameters.length)
                    throw new RangeError("Positional argument index " + index + " exceeds the function signature.");
            } else {
                if (!byName.has(key))
                    throw new TypeError("Unknown named argument '" + key + "' for function " + (metadata.name || fn.name || "<anonymous>") + ".");
                index = byName.get(key);
            }

            if (supplied[index])
                throw new TypeError("Argument '" + parameters[index].name + "' was supplied more than once.");
            supplied[index] = true;
            values[index] = args[key];
        }

        // Omitted values are passed as undefined so native JS default expressions
        // still run in their original lexical environment.
        for (let index = 0; index < parameters.length; index++) {
            if (supplied[index]) continue;
            const parameter = parameters[index];
            values[index] = undefined;
            if (Object.prototype.hasOwnProperty.call(parameter, "default")) {
                try {
                    if (typeof parameter.default === "string")
                        values[index] = JSON.parse(parameter.default);
                    else
                        values[index] = parameter.default;
                } catch (_) {
                    values[index] = undefined;
                }
            }
        }

        return fn.apply(undefined, values);
    }
}
