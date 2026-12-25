use /deal/query;
use ./elements;

// Dispatch an event using the target elem's own document/window context.
command trigger(eventName, value, options = {}) {
    const targets = Elements(value);
    const results = [];
    const mouseEvents = /^(click|dblclick|mousedown|mouseup|mouseover|mouseout|mouseenter|mouseleave|mousemove|contextmenu)$/;
    const keyboardEvents = /^(keydown|keyup|keypress)$/;
    const standardEvents = /^(input|change|submit|focus|blur|reset|invalid)$/;

    for (const elem of targets) {
        if (elem == null || typeof elem.dispatchEvent !== "function") continue;

        const document = elem.ownerDocument;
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

        results.push(elem.dispatchEvent(event));
    }

    return results;
}

// Native click preserves browser-default behavior for links and form controls.
command click(value) {
    const results = [];
    for (const elem of Elements(value)) {
        if (elem != null && typeof elem.click === "function")
            results.push(elem.click());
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
    for (const elem of Elements(value)) {
        if (elem != null && typeof elem.focus === "function")
            results.push(elem.focus(options));
    }
    return results;
}

command blur(value) {
    const results = [];
    for (const elem of Elements(value)) {
        if (elem != null && typeof elem.blur === "function")
            results.push(elem.blur());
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
    for (const elem of Elements(value)) {
        if (elem == null) continue;
        const form = elem.tagName && String(elem.tagName).toLowerCase() === "form"
            ? elem
            : elem.form || null;

        if (form != null && typeof form.requestSubmit === "function") {
            results.push(form === elem
                ? form.requestSubmit()
                : form.requestSubmit(elem));
        } else if (form != null && typeof form.dispatchEvent === "function") {
            results.push(...trigger("submit", form, options));
        } else if (typeof elem.dispatchEvent === "function") {
            results.push(...trigger("submit", elem, options));
        }
    }
    return results;
}
