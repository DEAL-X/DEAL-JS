use /deal/core;
use /deal/make/logical;

command #browser:identifier = application.Engine.Browser;

// tab, window, document, loaded, navigator, history are now accessed via:
// browser.Tab, browser.Tab.Window, browser.Tab.Window.document, browser.Loaded, browser.Tab.Window.navigator, browser.Tab.Window.history