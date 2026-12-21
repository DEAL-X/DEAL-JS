use /deal/core;
use ./all;
use ./any;
use ./one;

// UPDATE is a built-in Start instruction. This compatibility command defines

command #Update:start () {
    return Update.update(...arguments);
};

command #Update.all:start; // [TODO] to update all selected items (in an array, object, or even in the browser.window.document)
command #Update.one:start; // [TODO] to update one selected item (in an array, object, or even in the browser.window.document)
command #Update.any:start; // [TODO] to update any selected item(s) (in an array, object, or even in the browser.window.document)

// Core projection and collection helpers used by the built-in DEAL instructions.
command #Update.update = function () {
    // [TODO] The main update function
};