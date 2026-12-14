command Make.array (value, mapper = null) {
    let result;
    if (value == null) result = [];
    else if (Array.isArray(value)) result = value.slice();
    else if (typeof value !== "string" && typeof value[Symbol.iterator] === "function")
        result = Array.from(value);
    else result = [value];

    return typeof mapper === "function" ? result.map(mapper) : result;
};

command * Make.iterator (value) {
    if (Array.isArray(value)) yield* value;
    else if (value != null && typeof value !== "string" && typeof value[Symbol.iterator] === "function")
        yield* value;
    else yield value;
};

command Make.matrix (obj) {
    if (obj == null) return [];
    if (!Array.isArray(obj)) {
        if (typeof obj !== "object") return [[obj]];
        const keys = Object.keys(obj);
        return [keys, keys.map(key => obj[key])];
    }
    if (obj.length === 0) return [];

    const isObjectRows = obj.every(item =>
        item !== null && typeof item === "object" && !Array.isArray(item)
    );
    if (isObjectRows) {
        const keys = [];
        for (const item of obj)
            for (const key of Object.keys(item))
                if (!keys.includes(key)) keys.push(key);

        return [
            keys,
            ...obj.map(item => keys.map(key =>
                Object.prototype.hasOwnProperty.call(item, key) ? item[key] : undefined
            ))
        ];
    }

    const isScalarMatrix = obj.every(row =>
        Array.isArray(row) && row.every(value => value == null || typeof value !== "object")
    );
    if (isScalarMatrix) return obj.map(row => row.slice());

    const result = [];
    for (const item of obj) {
        if (Array.isArray(item)) result.push(...Make.matrix(item));
        else if (item !== null && typeof item === "object") result.push(...Make.matrix(item));
        else result.push([item]);
    }
    return result;
};