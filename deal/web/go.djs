use ./browser;

async command #Go:start() {
    loaded = false;
    const address = arguments.length > 0 ? arguments[0] : null;
    const previous = current;
    const goingBack = address == null || String(address).trim() === "";
    try {
        const result = arguments.length > 1
            ? await application.Engine.Browser.GoAsync(address, arguments[1])
            : await application.Engine.Browser.GoAsync(address);
        current = result == null ? null : String(result);

        if (current === null) {
            _BROWSER_navigationEntries = [];
            _BROWSER_navigationIndex = -1;
        } else if (goingBack) {
            if (current !== previous) {
                if (_BROWSER_navigationIndex > 0 &&
                    _BROWSER_navigationEntries[_BROWSER_navigationIndex - 1] === current) {
                    _BROWSER_navigationIndex--;
                } else {
                    _BROWSER_navigationEntries = previous === null ? [current] : [current, previous];
                    _BROWSER_navigationIndex = 0;
                }
            }
        } else {
            if (_BROWSER_navigationIndex < 0 ||
                _BROWSER_navigationEntries[_BROWSER_navigationIndex] !== previous) {
                _BROWSER_navigationEntries = previous === null ? [] : [previous];
                _BROWSER_navigationIndex = _BROWSER_navigationEntries.length - 1;
            }
            _BROWSER_navigationEntries.splice(_BROWSER_navigationIndex + 1);
            _BROWSER_navigationEntries.push(current);
            _BROWSER_navigationIndex = _BROWSER_navigationEntries.length - 1;
        }

        back = _BROWSER_navigationIndex > 0
            ? _BROWSER_navigationEntries[_BROWSER_navigationIndex - 1]
            : null;
        next = _BROWSER_navigationIndex >= 0 &&
            _BROWSER_navigationIndex < _BROWSER_navigationEntries.length - 1
            ? _BROWSER_navigationEntries[_BROWSER_navigationIndex + 1]
            : null;
        loaded = current !== null;
        await BROWSER_initializeHandlers(true);
        return result;
    } catch (reason) {
        loaded = false;
        throw reason;
    }
}