use deal/core;
use ./all;
use ./any;
use ./one;

// Backward-compatible function wrapper around the built-in SELECT implementation.
command #Select:start() {
    return DEAL_select(...arguments);
};

command #Select.all:start|function = (all);
command #Select.one:start|function = (one);
command #Select.any:start|function = (any);
