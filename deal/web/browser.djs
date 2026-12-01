use deal/core;
use deal/make/logical.djs;

command #browser:identifier = application.Engine.Browser;

command tab = null;
command window = null;
command document = null;

var _BROWSER_navigationEntries = [];
var _BROWSER_navigationIndex = -1;

async function BROWSER_initializeHandlers (refresh = false) {
    if(refresh || tab === null) {
        const tabs = await application.Engine.Browser.GetTabsAsync();
        tab = null;
        for (let i = 0; i < tabs.Count; i++) {
            if (tabs[i].IsCurrent) {
                tab = tabs[i];
                break;
            }
        }
        window = tab === null ? null : tab.Window;
        document = window === null ? null : window.Document;
    }
}