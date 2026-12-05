use deal/core;
use ./all;
use ./any;
use ./one;

// SELECT is a built-in Start instruction. This compatibility command defines
// the Select namespace used by optional commands such as "select any", "select
// all", and "select one"; ordinary SELECT is assembled by the compiler itself.
command #Select:start () {
    return DEAL_Select(...arguments);
};

command #Select.all:start|function = (all);
command #Select.one:start|function = (one);
command #Select.any:start|function = (any);
