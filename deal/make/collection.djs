use /deal/core;

command Make.arrayForce (obj, mapper = null) {
    let result;
    if (obj == null) result = [];
    else if (Array.isArray(obj)) result = obj.slice();
    else if (typeof obj !== "string" && typeof obj[Symbol.iterator] === "function")
        result = Array.from(obj);
    else result = [obj];

    return typeof mapper === "function" ? result.map(mapper) : result;
};

command Make.arrayTry(obj) {
    if (obj == null) return [];
    if (Array.isArray(obj)) return obj;
    
    let length = Number(obj.length);
    if (Number.isSafeInteger(length) && length >= 0 && length <= 100000) {
        let result = [];
        for (let index = 0; index < length; index++)
            result.push(obj[index]);
        return result;
    }

    if (Accept.isIterable(obj))
        return Array.from(obj);

    return [];
}

command Make.array(value) {
    if (value == null) return [];
    if (Array.isArray(value)) return value;

    let length = Number(value.length);
    if (typeof value !== "string"
        && (Number.isSafeInteger(length) && length >= 0
            || Accept.isIterable(value)))
        return Make.arrayTry(value);

    return [value];
}

command * Make.iterator (obj) {
    if (Array.isArray(obj)) yield* obj;
    else if (obj != null && typeof obj !== "string" && typeof obj[Symbol.iterator] === "function")
        yield* obj;
    else yield obj;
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