Use deal/web;

function assert(condition, message) {
    if (!condition) throw new Error(message);
}

// Keep the URL unquoted here intentionally: this is the DEAL command form
// users should be able to write, including a query string.
fetch https://jsonplaceholder.typicode.com/posts?_limit=5,
    then {
        assert(data instanceof Response, "The then handler must receive the Fetch Response as data.");
        assert(data.ok, "The JSONPlaceholder request should succeed.");
        Print data;
    },
    otherwise {
        throw new Error("The successful Fetch request unexpectedly failed: " + error);
    };

// Verify that the shorthand otherwise handler exposes both names.
fetch "http://[",
    then {
        throw new Error("The invalid URL unexpectedly succeeded.");
    },
    otherwise {
        assert(error != null, "The otherwise handler must expose its error argument as 'error'.");
        assert(reason === error, "The legacy 'reason' alias must remain available.");
        Print error;
    };
