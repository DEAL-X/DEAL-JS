use ./browser;

function WEB_goResult(result, address, previous, goingBack) {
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
    BROWSER_initializeHandlers(true);
    return result;
}

command #go:start() {
    loaded = false;
    const address = arguments.length > 0 ? arguments[0] : null;
    const previous = current;
    const goingBack = address == null || String(address).trim() === "";
    try {
        const result = arguments.length > 1
            ? application.Engine.Browser.Go(address, arguments[1])
            : application.Engine.Browser.Go(address);
        return WEB_goResult(result, address, previous, goingBack);
    } catch (reason) {
        loaded = false;
        throw reason;
    }
}

async command #goAsync:start() {
    loaded = false;
    const address = arguments.length > 0 ? arguments[0] : null;
    const previous = current;
    const goingBack = address == null || String(address).trim() === "";
    try {
        const result = arguments.length > 1
            ? await application.Engine.Browser.GoAsync(address, arguments[1])
            : await application.Engine.Browser.GoAsync(address);
        return WEB_goResult(result, address, previous, goingBack);
    } catch (reason) {
        loaded = false;
        throw reason;
    }
}