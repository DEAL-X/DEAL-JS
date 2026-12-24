// Select the first matching element or value.
// Return null when no match exists.
command #One:start:string() {
    let [query, source] = detect_Selector_Arguments(...arguments);

    if (query == null) return source;

    if (typeof query === "string" && !is_XPath(query)
        && source != null && source.querySelector != null)
        return select_CSS_One(query, source);

    let result = all(...arguments);
    return result != null && result.length > 0 ? result[0] : null;
}
