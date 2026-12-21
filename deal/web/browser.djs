use /deal/core;
use /deal/make/logical;

command #browser:identifier = application.Engine.Browser;

// tab, window, document, loaded, navigator, history are now accessed via:
// browser.tab, browser.window, browser.window.document, browser.Loaded, browser.window.navigator, browser.window.history