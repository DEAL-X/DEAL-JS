use deal/core;
use deal/make/logical.djs;

command #browser:identifier = application.Engine.Browser;

command tab = null;
command window = null;
command document = null;

command current = null;
command back = null;
command next = null;
command loaded = false;
command fetched = false;

var _BROWSER_navigationEntries = [];
var _BROWSER_navigationIndex = -1;

function BROWSER_initializeHandlers (refresh = false) {
    if(refresh || tab === null) {
        tab = application.Engine.Browser.Tab;
        window = tab === null ? null : tab.Window;
        document = window === null ? null : window.Document;
    }
}