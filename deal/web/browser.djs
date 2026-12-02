use deal/core;
use deal/make/logical;

command #browser:identifier = application.Engine.Browser;

command tab = null;
command window = null;
command document = null;

command loaded = false;


function BROWSER_initializeHandlers (refresh = false) {
    if(refresh || tab === null) {
        const tabs = application.Engine.Browser.GetTabs();
        tab = null;
        for (let i = 0; i < tabs.Count; i++) {
            if (tabs[i].IsCurrent) {
                tab = tabs[i];
                break;
            }
        }
        // If still no current tab, the C# side will have created one
        // Force a refresh to pick it up
        if (tab === null && !refresh) return BROWSER_initializeHandlers(true);
        window = tab === null ? null : tab.Window;
        document = window === null ? null : window.Document;
    }
}