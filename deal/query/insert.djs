use /deal/core;

command #Insert:start () {
    return Insert.insert(...arguments);
};

command #Insert.insert = function (target) {
    if (target == null) return target;
    let values = Array.from(arguments).slice(1);
    if (typeof target.record === "function" && target.records != null) {
        let records = Array.from(target.records);
        records.push(...values);
        target.records = records;
        return target;
    }
    if (Array.isArray(target)) {
        target.push(...values);
        return target;
    }
    if (typeof target === "object")
        for (const value of values)
            if (value != null && typeof value === "object" && !Array.isArray(value))
                Object.assign(target, value);
    return target;
};
