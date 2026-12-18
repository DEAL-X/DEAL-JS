use /deal/core;
use ./all;
use ./any;
use ./one;

// SELECT is a built-in Start instruction. This compatibility command defines
// the Select namespace used by optional commands such as "select any", "select
// all", and "select one"; ordinary SELECT is assembled by the compiler itself.
command #Select:start () {
    return Select.select(...arguments);
};

command #Select.all:start|function = (all);
command #Select.one:start|function = (one);
command #Select.any:start|function = (any);

// Core projection and collection helpers used by the built-in DEAL instructions.
command #Select.select = function () {
    if (arguments.length < 1) return null;
    if (arguments.length === 1) return arguments[0];

    const source = arguments[arguments.length - 1];
    let projections = Array.prototype.slice.call(arguments, 0, -1);

    if (projections.length > 0 && projections[projections.length - 1] == null)
        projections.pop();

    if (projections.length === 0 || projections.length === 1 && projections[0] == null)
        return source;

    if (projections.length === 1 && Array.isArray(projections[0]))
        projections = projections[0];

    if (Array.isArray(source) && typeof projections[0] === "function")
        return source.map(projections[0]);

    const isObject = value =>
        value !== null && typeof value === "object" && !Array.isArray(value);

    const toEntries = value => {
        if (Array.isArray(value))
            return value.map((item, index) => [String(index), item]);
        if (isObject(value))
            return Object.keys(value).map(key => [key, value[key]]);
        return [["0", value]];
    };

    const read = (record, key) => {
        if (record == null) return undefined;
        if (Array.isArray(record) || typeof record === "string") {
            const index = Number(key);
            if (Number.isInteger(index) && index >= 0)
                return record[index];
        }
        if (Object.prototype.hasOwnProperty.call(Object(record), key))
            return record[key];
        return undefined;
    };

    const fields = [];
    const addField = (outputKey, sourceKey) => {
        fields.push({ key: String(outputKey), source: sourceKey });
    };

    for (const projection of projections) {
        if (projection === "*") {
            fields.push({ all: true });
        } else if (typeof projection === "string" || typeof projection === "number") {
            addField(projection, projection);
        } else if (Array.isArray(projection)) {
            for (const key of projection) {
                if (key === "*") fields.push({ all: true });
                else addField(key, key);
            }
        } else if (isObject(projection)) {
            if (Object.prototype.hasOwnProperty.call(projection, "key")
                && Object.prototype.hasOwnProperty.call(projection, "value")) {
                addField(projection.key, projection.value);
            } else {
                for (const key of Object.keys(projection))
                    addField(key, projection[key]);
            }
        }
    }

    const project = record => {
        const output = {};
        for (const field of fields) {
            if (field.all) {
                for (const [key, value] of toEntries(record))
                    output[key] = value;
            } else {
                const value = read(record, field.source);
                if (value !== undefined || record != null
                    && Object.prototype.hasOwnProperty.call(Object(record), field.source))
                    output[field.key] = value;
            }
        }
        return output;
    };

    const singleValueProjection = fields.length === 1 && !fields[0].all
        && projections.length === 1
        && (typeof projections[0] === "string" || typeof projections[0] === "number");

    if (Array.isArray(source)
        || source != null && typeof source !== "string"
            && typeof source[Symbol.iterator] === "function") {
        const records = Array.isArray(source) ? source : Array.from(source);
        if (singleValueProjection)
            return records.map(record => read(record, fields[0].source));
        return records.map(project);
    }

    if (singleValueProjection)
        return [read(source, fields[0].source)];

    return project(source);
};

command Select.collect = function () {
    if (arguments.length < 1) return null;

    const result = {};
    let column = 1;

    const isRecord = value =>
        value !== null && typeof value === "object" && !Array.isArray(value);

    const add = value => {
        if (Array.isArray(value)) {
            for (const item of value) add(item);
            return;
        }

        if (isRecord(value)) {
            const keys = Object.keys(value);
            if (Object.prototype.hasOwnProperty.call(value, "key")
                && Object.prototype.hasOwnProperty.call(value, "value")
                && keys.every(key => key === "key" || key === "value")) {
                result[String(value.key)] = value.value;
                return;
            }

            for (const key of keys)
                result[key] = value[key];
            return;
        }

        result["COLUMN" + column++] = value;
    };

    for (let i = 0; i < arguments.length; i++)
        add(arguments[i]);

    return result;
};

