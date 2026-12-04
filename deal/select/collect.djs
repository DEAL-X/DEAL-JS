use deal/core;

// Backward-compatible function wrapper around the built-in COLLECT implementation.
command #Collect:start() {
    return DEAL_collect(...arguments);
}
