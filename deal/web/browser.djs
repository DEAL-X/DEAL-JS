use /deal/core;
use /deal/make/logical;

command #browser:identifier = application.Engine.Browser;

// page, window, document, loaded, navigator, history are now accessed via:
// browser.page, browser.window, browser.window.document, browser.Loaded, browser.window.navigator, browser.window.history