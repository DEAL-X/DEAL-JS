// Select the first matching element or value.
// Return null when no match exists.
use ./select;
use ./all;

command #One:start:string() {
    let [query, source] = Select.fragment(...arguments);

    if (query == null) return source;

    if (typeof query === "string" && !Accept.isXPath(query)
        && source != null && source.querySelector != null)
        return Select.oneByCSS(query, source);

    let result = all(...arguments);
    return result != null && result.length > 0 ? result[0] : null;
}

command #Select.one:start|function:string = (one);