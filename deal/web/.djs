use /deal/core;
use ./basics;
use ./elements;
use ./actions;
use /deal/data/temporary;
use /deal/make/logical;

reserve #Download:identifier as "Download";
reserve #Send:identifier as "Send";

// Navigation state: browser.Current, browser.Back, browser.Next
// Page state: browser.IsLoaded, browser.IsComplete, browser.WaitToComplete