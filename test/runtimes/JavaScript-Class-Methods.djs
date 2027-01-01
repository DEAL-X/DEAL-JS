// Isolate JavaScript class method names from DEAL accessibility resolution.
use /deal/core;

private first = function (query = null) {
    return "private:" + query;
};

class RuntimeFile {
    first(query = null) {
        return query;
    }

    inspect(query = null) {
        return first(query);
    }
}

const file = new RuntimeFile();
if (file.first("method") !== "method")
    throw new Error("A class method name was rewritten as an accessibility-qualified identifier.");

if (file.inspect("private") !== "private:private")
    throw new Error("A private DEAL function reference inside a class method was not resolved.");

