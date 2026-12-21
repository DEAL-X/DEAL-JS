use /deal/core;
use ./all;
use ./any;
use ./one;

// INSERT is a built-in Start instruction. This compatibility command defines

command #Insert:start () {
    return Insert.insert(...arguments);
};

command #Insert.all:start; // [TODO] to insert all selected items (into array, object, or even in the browser.window.document)
command #Insert.one:start; // [TODO] to insert one selected item (into array, object, or even in the browser.window.document)
command #Insert.any:start; // [TODO] to insert any selected item(s) (into array, object, or even in the browser.window.document)

// Core projection and collection helpers used by the built-in DEAL instructions.
command #Insert.insert = function () {
    // [TODO] The main insert function
};