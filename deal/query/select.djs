use /deal/core;
use /deal/make/collection;
use ./accept;

// SELECT is a built-in Start instruction. This compatibility command defines
command #Select:start () {
    if(arguments.length > 3 and "string" === typeof arguments[0]){
        switch(arguments[0].toLowerCase()){
            case "query":
            case "css":
            case "selector":
                return global["Select"]["byQuery"](...global["Select"]["fragment"](...Array.from(arguments).slice(1)));
            case "xpath": 
                return global["Select"]["byXPath"](...global["Select"]["fragment"](...Array.from(arguments).slice(1)));
            case "path": 
                return global["Select"]["byPath"](...global["Select"]["fragment"](...Array.from(arguments).slice(1)));
            case "pattern": 
            case "regex": 
            case "regexp": 
                return global["Select"]["byPattern"](...global["Select"]["fragment"](...Array.from(arguments).slice(1)));
        }
    }
    return global["Select"]["select"](...arguments);
};

command Select.defaultSource() {
    if (typeof browser === "undefined" || browser == null) return null;
    try {
        return browser.window.document || null;
    } catch (error) {
        return null;
    }
}

command Select.fragment() {
    // Do not touch the live browser when the caller supplied an explicit source.
    let source = arguments.length >= 2 ? null : Select.defaultSource();
    if (arguments.length <= 0) return [null, source];

    let query = arguments[0];

    switch (arguments.length) {
        case 1:
            if (query instanceof RegExp) break;
            if (Array.isArray(query) || query != null && typeof query === "object") {
                source = query;
                query = null;
            }
            break;
        case 2:
            source = arguments[1];
            break;
        case 3:
            query = [arguments[0], arguments[1]];
            source = arguments[2];
            break;
        default:
            query = Array.from(arguments).slice(0, -1);
            source = arguments[arguments.length - 1];
            break;
    }

    return [query, source];
}

command Select.matches(query, value) {
    if (typeof query === "function") return !!query(value);

    if (query instanceof RegExp) {
        query.lastIndex = 0;
        return query.test(value == null ? "" : String(value));
    }

    if (query == null || typeof query !== "object")
        return value === query;

    if (Array.isArray(query)) {
        if (!Array.isArray(value) || query.length > value.length) return false;
        for (let index = 0; index < query.length; index++)
            if (!Select.matches(query[index], value[index])) return false;
        return true;
    }

    if (value == null || typeof value !== "object") return false;
    return Object.keys(query).every(key =>
        Object.prototype.hasOwnProperty.call(value, key)
        && Select.matches(query[key], value[key]));
}

// Return the XPath matches relative to a document or element.
command Select.byXPath(query, source) {
    let result = [];
    let root = source;
    if (!root) return result;

    let doc = root.nodeType == 9 ? root : root.ownerDocument;
    if (!doc || doc.evaluate == null) return result;

    let snapshotType = 7;
    if (typeof XPathResult !== "undefined")
        snapshotType = XPathResult.ORDERED_NODE_SNAPSHOT_TYPE;
    else if (doc.defaultView && doc.defaultView.XPathResult)
        snapshotType = doc.defaultView.XPathResult.ORDERED_NODE_SNAPSHOT_TYPE;

    let evaluated = doc.evaluate(query, root, null, snapshotType, null);
    let length = Number(evaluated.snapshotLength) || 0;
    for (let index = 0; index < length; index++)
        result.push(evaluated.snapshotItem(index));

    return result;
}

// Select using a CSS selector from a document, element, or browser proxy.
command Select.byQuery(query, source) {
    if (!source) return [];

    if (source.querySelectorAll != null)
        return Make.arrayTry(source.querySelectorAll(query));

    // A collection of documents/elements can be searched as one logical root.
    let sourceLength = Number(source.length);
    let isArrayLike = Number.isSafeInteger(sourceLength) && sourceLength >= 0;
    if (typeof source !== "string"
        && (Array.isArray(source) || isArrayLike || Accept.isIterable(source))) {
        let result = [];
        let seen = new Set();
        for (let root of Make.arrayTry(source)) {
            for (let item of Select.byQuery(query, root)) {
                if (!seen.has(item)) {
                    seen.add(item);
                    result.push(item);
                }
            }
        }
        return result;
    }

    return [];
}

// Return the first CSS match without materializing the complete NodeList.
command Select.oneByCSS(query, source) {
    if (!source) return null;

    if (source.querySelector != null)
        return source.querySelector(query) || null;

    let sourceLength = Number(source.length);
    let isArrayLike = Number.isSafeInteger(sourceLength) && sourceLength >= 0;
    if (typeof source !== "string"
        && (Array.isArray(source) || isArrayLike || Accept.isIterable(source))) {
        for (let root of Make.arrayTry(source)) {
            let item = Select.oneByCSS(query, root);
            if (item != null) return item;
        }
    }

    return null;
}

// Resolve a property or index path through objects and arrays.
command Select.byPath(path, source) {
    let current = [source];
    for (let part of path) {
        let next = [];
        for (let value of current) {
            if (value == null) continue;
            let isIndex = /^-?\d+$/.test(String(part));

            if (typeof value === "string" && isIndex) {
                let index = Number(part);
                if (index < 0) index += value.length;
                if (Number.isInteger(index) && index >= 0 && index < value.length)
                    next.push(value[index]);
            } else if (Array.isArray(value)
                || typeof value !== "string" && Accept.isIterable(value)) {
                let items = Array.isArray(value) ? value : Make.array(value);
                if (isIndex) {
                    let index = Number(part);
                    if (index < 0) index += items.length;
                    if (Number.isInteger(index) && index >= 0 && index < items.length)
                        next.push(items[index]);
                } else {
                    for (let item of items)
                        if (item != null && Object.prototype.hasOwnProperty.call(Object(item), part))
                            next.push(item[part]);
                }
            } else if (typeof value === "object") {
                if (Object.prototype.hasOwnProperty.call(value, part))
                    next.push(value[part]);
            }
        }
        current = next;
    }
    return current;
}

// Match a regular expression against string values and object keys.
command Select.byPattern(pattern, source) {
    let result = [];
    for (let value of Make.array(source)) {
        if (typeof value === "string") {
            pattern.lastIndex = 0;
            if (pattern.test(value)) result.push(value);
        } else if (value != null && typeof value === "object") {
            for (let key of Object.keys(value)) {
                pattern.lastIndex = 0;
                if (pattern.test(key)) {
                    result.push(value[key]);
                    continue;
                }

                if (typeof value[key] === "string") {
                    pattern.lastIndex = 0;
                    if (pattern.test(value[key])) result.push(value[key]);
                }
            }
        }
    }
    return result;
}

// Core projection and collection helpers used by the built-in DEAL instructions.
command Select.select = function () {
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

    const readValue = (record, key) => {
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
                const value = readValue(record, field.source);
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
        const records = Array.isArray(source) ? source : Make.array(source);
        if (singleValueProjection)
            return records.map(record => readValue(record, fields[0].source));
        return records.map(project);
    }

    if (singleValueProjection)
        return [readValue(source, fields[0].source)];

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

