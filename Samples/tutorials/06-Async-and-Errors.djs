// LESSON 06 — Asynchronous work and errors
// Goal: distinguish synchronous calls from explicitly asynchronous methods.
// Requirement: run in a configured host with network access.

Use deal/core;
Use deal/web;

// WILL creates a Promise workflow. Use Async-suffixed methods when the
// operation itself should be asynchronous; WILL does not background sync work.
Will fetchAsync("https://example.com/");
then begin:
    // The response body is read asynchronously as well.
    return data.textAsync();
end;
then begin:
    Print "Downloaded characters: " + data.length;
end;
otherwise begin:
    // "reason" contains the rejection reason from the failed Promise.
    Log.error("The request failed: " + reason);
end;

// Exercise: change the URL to a trusted endpoint and add a status check
// before reading the body. Compare this with the synchronous Fetch lesson.
