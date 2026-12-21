use /deal/core;
use ./all;
use ./any;
use ./one;

// DELETE is a built-in Start instruction. This compatibility command defines

command #Delete:start () {
    return Delete.delete(...arguments);
};

command #Delete.all:start; // [TODO] to delete all selected items (from array, object, or even from browser.window.document)
command #Delete.one:start; // [TODO] to delete one selected item (from array, object, or even from browser.window.document)
command #Delete.any:start; // [TODO] to delete any selected item(s) (from array, object, or even from browser.window.document)

// Core projection and collection helpers used by the built-in DEAL instructions.
command #Delete.delete = function () {
    // [TODO] The main delete function
};