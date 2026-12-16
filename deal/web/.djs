use deal/core;
use ./basics;
use deal/data/temporary;
use deal/make/logical;

reserve #Download:identifier as "Download";
reserve #Send:identifier as "Send";

command current = null;
command back = null;
command next = null;

var _WEB_navigationEntries = [];
var _WEB_navigationIndex = -1;

function _WEB_update(){
    back = _WEB_navigationIndex > 0
        ? _WEB_navigationEntries[_WEB_navigationIndex - 1]
        : null;
    next = _WEB_navigationIndex >= 0 &&
        _WEB_navigationIndex < _WEB_navigationEntries.length - 1
        ? _WEB_navigationEntries[_WEB_navigationIndex + 1]
        : null;
}