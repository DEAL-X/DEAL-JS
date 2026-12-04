// LESSON 05 — Browser navigation and Fetch
// Goal: see how DEAL instructions work with browser objects and HTTP responses.
// Requirement: run inside a configured DEAL.JS host with a supported browser driver.

Use deal/core;
Use deal/web;

// Browser scope: load opens a page and returns a page handle.
Consider page be browser.load("https://example.com", 60000);
Print page;

// The current tab exposes the familiar browser-object API.
Consider tab be browser.tab;
Print tab.window.document.title;
Print tab.window.location.href;

// Fetch is the host transport. Its default form is synchronous.
Consider response be fetch("https://example.com/");
If response.ok,
    Print "HTTP request succeeded: " + response.status;
Otherwise,
    Log error "HTTP request returned status " + response.status;

// Use only public pages or endpoints you are authorized to access.
// Exercise: fetch a JSON endpoint and inspect response.json().
