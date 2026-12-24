use /deal/core;

// Import the public selectors along with the shared selector helpers.
use /deal/query/all;
use /deal/query/any;
use /deal/query/one;

function selector_DefaultSource() {
    if (typeof browser === "undefined" || browser == null) return null;
    try {
        return browser.window.document || null;
    } catch (error) {
        return null;
    }
}

function selector_ToArray(value) {
    if (value == null) return [];
    if (Array.isArray(value)) return value;

    // BrowserObject proxies expose remote NodeList length/index access, but are
    // not necessarily iterable in the host JavaScript runtime.
    let length = Number(value.length);
    if (Number.isSafeInteger(length) && length >= 0 && length <= 100000) {
        let result = [];
        for (let index = 0; index < length; index++)
            result.push(value[index]);
        return result;
    }

    if (typeof value !== "string" && typeof value[Symbol.iterator] === "function")
        return Array.from(value);

    return [];
}

function detect_Selector_Arguments() {
    let source = selector_DefaultSource();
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
            query = Array.from(arguments).slice(0, 3);
            source = arguments[arguments.length - 1];
            break;
    }

    return [query, source];
}

// Determine whether a string represents an XPath expression.
command is_XPath(query) {
    return typeof query == "string"
        && /^(\.\/|\.\/\/|\/|\/\/|\().*/.test(query);
}

// Return the XPath matches relative to a document or element.
command select_XPath(query, source) {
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
command select_CSS(query, source) {
    if (!source) return [];

    if (source.querySelectorAll != null)
        return selector_ToArray(source.querySelectorAll(query));

    // A collection of documents/elements can be searched as one logical root.
    let sourceLength = Number(source.length);
    let isArrayLike = Number.isSafeInteger(sourceLength) && sourceLength >= 0;
    if (typeof source !== "string"
        && (Array.isArray(source) || isArrayLike || typeof source[Symbol.iterator] === "function")) {
        let result = [];
        let seen = new Set();
        for (let root of selector_ToArray(source)) {
            for (let item of select_CSS(query, root)) {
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
command select_CSS_One(query, source) {
    if (!source) return null;

    if (source.querySelector != null)
        return source.querySelector(query) || null;

    let sourceLength = Number(source.length);
    let isArrayLike = Number.isSafeInteger(sourceLength) && sourceLength >= 0;
    if (typeof source !== "string"
        && (Array.isArray(source) || isArrayLike || typeof source[Symbol.iterator] === "function")) {
        for (let root of selector_ToArray(source)) {
            let item = select_CSS_One(query, root);
            if (item != null) return item;
        }
    }

    return null;
}

// Resolve a property or index path through objects and arrays.
command select_Path(path, source) {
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
                || typeof value !== "string" && value != null
                    && typeof value[Symbol.iterator] === "function") {
                let items = Array.isArray(value) ? value : Array.from(value);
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

// Match a regular expression against strings, object keys, or iterable vals.
command select_Regex(pattern, source) {
    let result = [];
    let vals = source != null && typeof source != "string"
        && typeof source[Symbol.iterator] == "function" ? Array.from(source) : source;

    if (Array.isArray(vals)) {
        for (let value of vals) {
            if (typeof value == "string") {
                pattern.lastIndex = 0;
                if (pattern.test(value)) result.push(value);
            } else if (value != null && typeof value == "object") {
                for (let key of Object.keys(value)) {
                    pattern.lastIndex = 0;
                    if (pattern.test(key)) result.push(value[key]);
                }
            }
        }
    } else if (typeof vals == "string") {
        pattern.lastIndex = 0;
        if (pattern.test(vals)) result.push(vals);
    } else if (vals != null && typeof vals == "object") {
        for (let key of Object.keys(vals)) {
            pattern.lastIndex = 0;
            if (pattern.test(key)) result.push(vals[key]);
        }
    }
    return result;
}
