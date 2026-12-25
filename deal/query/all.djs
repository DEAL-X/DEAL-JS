// Detect selector arguments.
// Supported overloads:
//     all(query)
//     all(query, source)
//     all(location, query, source)
//     all(location, query, subquery, source)
//
// Source can be:
//     an object, an array, an iterable, a generator,
//     an HTMLDocument, an XMLDocument,
//     an HTMLElement, or an XMLElement.

// Select all elements or values matching the specified selector
// from a document, element, object, array, or iterable.
use ./select;

command #All:start:string() {
    let [query, source] = Select.fragment(...arguments);

    if (query == null) return source == null ? [] : source;

    let qt = typeof query;

    if (Array.isArray(query))
        return Select.byPath(query, source);

    if (query instanceof RegExp)
        return Select.byPattern(query, source);

    if (qt === "string") {
        if (Accept.isXPath(query))
            return Select.byXPath(query, source);

        let sourceLength = source == null ? NaN : Number(source.length);
        let sourceIsArrayLike = Number.isSafeInteger(sourceLength) && sourceLength >= 0;
        let firstSourceItem = sourceIsArrayLike && sourceLength > 0 ? source[0] : null;
        let sourceIsDomCollection = sourceIsArrayLike
            && firstSourceItem != null && firstSourceItem.querySelectorAll != null;
        if (source != null && (source.querySelectorAll != null || sourceIsDomCollection))
            return Select.byQuery(query, source);

        if (source != null && typeof source === "object"
            && Object.prototype.hasOwnProperty.call(source, query))
            return [source[query]];

        if (source != null && typeof source !== "string"
            && Accept.isIterable(source)) {
            let result = [];
            for (let item of Make.arrayTry(source)) {
                if (item == null) continue;
                if (typeof item === "object"
                    && Object.prototype.hasOwnProperty.call(item, query)) {
                    result.push(item[query]);
                } else if (typeof item === "string" && item.includes(query)) {
                    result.push(item);
                } else if (typeof item === "object" && query.includes(".")) {
                    result.push(...Select.byPath(query.split("."), item));
                }
            }
            return result;
        }

        if (typeof source === "string")
            return source.includes(query) ? [source] : [];

        if (source != null && typeof source === "object" && query.includes("."))
            return Select.byPath(query.split("."), source);

        return [];
    }

    if (qt === "number") {
        let items = Make.arrayTry(source);
        let index = query < 0 ? items.length + query : query;
        return Number.isInteger(index) && index >= 0 && index < items.length
            ? [items[index]]
            : [];
    }

    if (qt === "function")
        return Make.array(source).filter(query);

    if (qt === "object" && query != null) {
        return Make.array(source).filter(item =>
            Select.matches(query, item));
    }

    return [];
}

command #Select.all:start|function:string = (all);