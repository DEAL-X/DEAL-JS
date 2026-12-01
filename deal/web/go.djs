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
            _WEB_navigationEntries = [];
            _WEB_navigationIndex = -1;
        } else if (goingBack) {
            if (current !== previous) {
                if (_WEB_navigationIndex > 0 &&
                    _WEB_navigationEntries[_WEB_navigationIndex - 1] === current) {
                    _WEB_navigationIndex--;
                } else {
                    _WEB_navigationEntries = previous === null ? [current] : [current, previous];
                    _WEB_navigationIndex = 0;
                }
            }
        } else {
            if (_WEB_navigationIndex < 0 ||
                _WEB_navigationEntries[_WEB_navigationIndex] !== previous) {
                _WEB_navigationEntries = previous === null ? [] : [previous];
                _WEB_navigationIndex = _WEB_navigationEntries.length - 1;
            }
            _WEB_navigationEntries.splice(_WEB_navigationIndex + 1);
            _WEB_navigationEntries.push(current);
            _WEB_navigationIndex = _WEB_navigationEntries.length - 1;
        }
        _WEB_update();

        loaded = current !== null;
        await BROWSER_initializeHandlers(true);
        return result;
    } catch (reason) {
        loaded = false;
        throw reason;
    }
}