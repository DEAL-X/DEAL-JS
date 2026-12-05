use deal/core;
use ./all;
use ./any;
use ./one;

// SELECT is a built-in Start instruction. This module only adds optional
// selector commands such as "select any", "select all", and "select one".

command #Select.all:start|function = (all);
command #Select.one:start|function = (one);
command #Select.any:start|function = (any);
