use /deal/core;

command #Update:start () {
    return Update.update(...arguments);
};

command #Update.update = function (target, fields, where = null) {
    if (target == null || fields == null) return target;
    if (typeof where !== "function") where = () => true;
    if (typeof target.record === "function" && target.records != null) {
        let records = Array.from(target.records);
        for (const record of records)
            if (where(record) && record != null && typeof record === "object")
                Object.assign(record, fields);
        target.records = records;
        return target;
    }
    if (Array.isArray(target)) {
        for (const item of target) {
            if (Array.isArray(item) || item != null && typeof item.record === "function")
                Update.update(item, fields, where);
            else if (item != null && typeof item === "object" && where(item))
                Object.assign(item, fields);
        }
        return target;
    }
    if (typeof target === "object" && where(target))
        Object.assign(target, fields);
    return target;
};
