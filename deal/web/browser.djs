use /deal/core;
use /deal/make/logical;

command #browser:identifier = application.Engine.Browser;

// page, window, document, loaded, navigator, history are now accessed via:
// browser.IsLoaded / browser.IsLoadedAsync: document load state
// browser.IsComplete / browser.IsCompleteAsync: full page completion state
// browser.WaitToComplete: wait for full completion after navigation (default: false)
// browser.page, browser.window, browser.window.document, browser.window.navigator, browser.window.history