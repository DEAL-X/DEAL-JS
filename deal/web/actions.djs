use /deal/query;
use ./elements;

// Dispatch an event using the target element's own document/window context.
command trigger(eventName, value, options = {}) {
    const targets = elements(value);
    const results = [];
    const mouseEvents = /^(click|dblclick|mousedown|mouseup|mouseover|mouseout|mouseenter|mouseleave|mousemove|contextmenu)$/;
    const keyboardEvents = /^(keydown|keyup|keypress)$/;
    const standardEvents = /^(input|change|submit|focus|blur|reset|invalid)$/;

    for (const element of targets) {
        if (element == null || typeof element.dispatchEvent !== "function") continue;

        const document = element.ownerDocument;
        const view = document && document.defaultView;
        if (view == null) continue;

        const settings = Object.assign({
            bubbles: !/^(focus|blur|mouseenter|mouseleave)$/.test(eventName),
            cancelable: true,
            composed: true
        }, options || {});

        const EventType = mouseEvents.test(eventName)
            ? view.MouseEvent
            : keyboardEvents.test(eventName)
                ? view.KeyboardEvent
                : eventName === "input" && view.InputEvent
                    ? view.InputEvent
                    : eventName === "submit" && view.SubmitEvent
                        ? view.SubmitEvent
                        : standardEvents.test(eventName)
                            ? view.Event
                            : view.CustomEvent;

        let event;
        if (typeof EventType === "function") {
            event = new EventType(eventName, settings);
        } else {
            event = document.createEvent("Event");
            event.initEvent(eventName, !!settings.bubbles, !!settings.cancelable);
        }

        results.push(element.dispatchEvent(event));
    }

    return results;
}

// Native click preserves browser-default behavior for links and form controls.
command click(value) {
    const results = [];
    for (const element of elements(value)) {
        if (element != null && typeof element.click === "function")
            results.push(element.click());
    }
    return results;
}

command dblclick(value, options) {
    return trigger("dblclick", value, options);
}

command hover(value, options) {
    const over = trigger("mouseover", value, options);
    const entered = trigger("mouseenter", value, options);
    return { over: over, entered: entered };
}

command enter(value, options) {
    return trigger("mouseenter", value, options);
}

command leave(value, options) {
    return trigger("mouseleave", value, options);
}

command focus(value, options) {
    const results = [];
    for (const element of elements(value)) {
        if (element != null && typeof element.focus === "function")
            results.push(element.focus(options));
    }
    return results;
}

command blur(value) {
    const results = [];
    for (const element of elements(value)) {
        if (element != null && typeof element.blur === "function")
            results.push(element.blur());
    }
    return results;
}

command change(value, options) {
    return trigger("change", value, options);
}

command input(value, options) {
    return trigger("input", value, options);
}

command submit(value, options) {
    const results = [];
    for (const element of elements(value)) {
        if (element == null) continue;
        const form = element.tagName && String(element.tagName).toLowerCase() === "form"
            ? element
            : element.form || null;

        if (form != null && typeof form.requestSubmit === "function") {
            results.push(form === element
                ? form.requestSubmit()
                : form.requestSubmit(element));
        } else if (form != null && typeof form.dispatchEvent === "function") {
            results.push(...trigger("submit", form, options));
        } else if (typeof element.dispatchEvent === "function") {
            results.push(...trigger("submit", element, options));
        }
    }
    return results;
}
