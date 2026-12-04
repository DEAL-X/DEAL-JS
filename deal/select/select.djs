use deal/core;
use ./all;
use ./any;
use ./one;

// Backward-compatible module entry point. The projection algorithm is shared
// with the built-in SELECT instruction in deal/core/global.js.
command #Select:start () {
    return DEAL_Select(...arguments);
};

command #Select.all:start|function = (all);
command #Select.one:start|function = (one);
command #Select.any:start|function = (any);
