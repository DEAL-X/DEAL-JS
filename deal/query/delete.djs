use /deal/core;

command #Delete:start () {
    return Delete.delete(...arguments);
};

// The last argument is the WHERE predicate. Native DELETE without WHERE is
// kept in the compiler and never enters this command.
command Delete.delete = function (targets, predicate) {
    if (arguments.length < 2 || typeof predicate !== "function")
        throw new TypeError("DEAL DELETE requires a target and a WHERE predicate.");

    function remove(target) {
        if (target == null) return undefined;
        if (typeof target.record === "function" && target.records != null) {
            let records = Array.from(target.records);
            for (let index = records.length - 1; index >= 0; index--)
                if (Delete.delete(records[index], predicate) === undefined)
                    records.splice(index, 1);
            target.records = records;
            return target;
        }
        if (Array.isArray(target)) {
            for (let index = target.length - 1; index >= 0; index--)
                if (Delete.delete(target[index], predicate) === undefined)
                    target.splice(index, 1);
            return target.length ? target : undefined;
        }
        if (!predicate(target)) return target;
        if (typeof target === "object")
            for (const key of Object.keys(target)) delete target[key];
        return undefined;
    }

    if (arguments.length === 2) return remove(targets);
    const collection = Array.from(arguments).slice(0, -1);
    for (let index = collection.length - 1; index >= 0; index--)
        if (Delete.delete(collection[index], predicate) === undefined)
            collection.splice(index, 1);
    return collection.length ? collection : undefined;
};
