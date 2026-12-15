// Runtime support for named and mixed function arguments.
var __dealFunctionMetadata = new WeakMap();

class DEAL {

    static register(fn, metadata) {
        if (typeof fn !== "function")
            throw new TypeError("DEAL.register expects a function.");
        if (!metadata || !Array.isArray(metadata.parameters))
            throw new TypeError("Invalid DEAL function metadata.");
        __dealFunctionMetadata.set(fn, metadata);
        return fn;
    }

    // Bind a method receiver while carrying metadata to the bound function.
    static bind(fn, self) {
        if (typeof fn !== "function")
            throw new TypeError("DEAL.bind expects a function.");
        const bound = fn.bind(self);
        const metadata = __dealFunctionMetadata.get(fn);
        if (metadata) __dealFunctionMetadata.set(bound, metadata);
        return bound;
    }

    // Resolve a member and bind it with one evaluation of the receiver.
    static bindMember(self, property) {
        if (self == null)
            throw new TypeError("DEAL.bindMember expects a non-null receiver.");
        return this.bind(self[property], self);
    }

    static invoke(fn, args = []) {
        if (typeof fn !== "function")
            throw new TypeError("DEAL.invoke expects a function.");

        // Positional calls can use the native path without signature metadata.
        if (Array.isArray(args))
            return fn.apply(undefined, args);

        if (args === null || typeof args !== "object")
            throw new TypeError("DEAL.invoke arguments must be an array or an object.");

        const metadata = __dealFunctionMetadata.get(fn);
        if (!metadata || !Array.isArray(metadata.parameters))
            throw new TypeError("No DEAL parameter metadata is registered for this function.");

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

        // Defaults are retained in metadata for reflection. Passing undefined for
        // omitted values also lets native JavaScript default expressions execute
        // in their original lexical environment (including per-call expressions).
        for (let index = 0; index < parameters.length; index++) {
            if (supplied[index]) continue;
            const parameter = parameters[index];
            values[index] = undefined;
            if (Object.prototype.hasOwnProperty.call(parameter, "default")) {
                // Literal defaults can be materialized from metadata. For
                // expression defaults, undefined intentionally delegates to
                // the function's native default expression and lexical scope.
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
