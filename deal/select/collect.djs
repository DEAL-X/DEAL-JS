use deal/core;

// Backward-compatible module entry point. The collection algorithm is shared
// with the built-in COLLECT instruction in deal/core/global.js.
command #Collect:start() {
    return DEAL_Collect(...arguments);
}
