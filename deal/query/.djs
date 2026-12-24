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

function selector_IsIterable(value) {
    if (value == null || typeof value === "string") return false;
    try {
        return typeof value[Symbol.iterator] === "function";
    } catch (error) {
        return false;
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

    if (selector_IsIterable(value))
        return Array.from(value);

    return [];
}

function selector_ToCandidates(value) {
    if (value == null) return [];
    if (Array.isArray(value)) return value;

    let length = Number(value.length);
    if (typeof value !== "string"
        && (Number.isSafeInteger(length) && length >= 0
            || selector_IsIterable(value)))
        return selector_ToArray(value);

    return [value];
}

function selector_Matches(value, query) {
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
            if (!selector_Matches(value[index], query[index])) return false;
        return true;
    }

    if (value == null || typeof value !== "object") return false;
    return Object.keys(query).every(key =>
        Object.prototype.hasOwnProperty.call(value, key)
        && selector_Matches(value[key], query[key]));
}

function detect_Selector_Arguments() {
    // Do not touch the live browser when the caller supplied an explicit source.
    let source = arguments.length >= 2 ? null : selector_DefaultSource();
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
        && (Array.isArray(source) || isArrayLike || selector_IsIterable(source))) {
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
        && (Array.isArray(source) || isArrayLike || selector_IsIterable(source))) {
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
                || typeof value !== "string" && selector_IsIterable(value)) {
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

// Match a regular expression against string values and object keys.
command select_Regex(pattern, source) {
    let result = [];
    for (let value of selector_ToCandidates(source)) {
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
