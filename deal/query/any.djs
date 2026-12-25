// Select a single match or multiple matches.
// Return the single value when exactly one match exists;
// otherwise return the result array.
use ./select;
use ./all;

command #Any:start:string() {
    let [query, source] = Select.fragment(...arguments);

    if (query == null) return source;

    let result = all(...arguments);

    if (result.length == 1) return result[0];
    return result;
}

command #Select.any:start|function:string = (any);