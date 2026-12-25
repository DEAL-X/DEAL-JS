use /deal/query;
use ./elements;

// Dispatch an event using the target element's own document/window context.
command actionTrigger(eventName, value, options = {}) {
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
command actionClick(value) {
    const results = [];
    for (const element of elements(value)) {
        if (element != null && typeof element.click === "function")
            results.push(element.click());
    }
    return results;
}

command actionDblclick(value, options) {
    return actionTrigger("dblclick", value, options);
}

command actionHover(value, options) {
    const over = actionTrigger("mouseover", value, options);
    const entered = actionTrigger("mouseenter", value, options);
    return { over: over, entered: entered };
}

command actionEnter(value, options) {
    return actionTrigger("mouseenter", value, options);
}

command actionLeave(value, options) {
    return actionTrigger("mouseleave", value, options);
}

command actionFocus(value, options) {
    const results = [];
    for (const element of elements(value)) {
        if (element != null && typeof element.focus === "function")
            results.push(element.focus(options));
    }
    return results;
}

command actionBlur(value) {
    const results = [];
    for (const element of elements(value)) {
        if (element != null && typeof element.blur === "function")
            results.push(element.blur());
    }
    return results;
}

command actionChange(value, options) {
    return actionTrigger("change", value, options);
}

command actionInput(value, options) {
    return actionTrigger("input", value, options);
}

command actionSubmit(value, options) {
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
            results.push(...actionTrigger("submit", form, options));
        } else if (typeof element.dispatchEvent === "function") {
            results.push(...actionTrigger("submit", element, options));
        }
    }
    return results;
}

command #Trigger:start|function:string = (actionTrigger);
command #Click:start|function:string = (actionClick);
command #DblClick:start|function:string = (actionDblclick);
command #Hover:start|function:string = (actionHover);
command #Enter:start|function:string = (actionEnter);
command #Leave:start|function:string = (actionLeave);
command #Focus:start|function:string = (actionFocus);
command #Blur:start|function:string = (actionBlur);
command #Change:start|function:string = (actionChange);
command #Input:start|function:string = (actionInput);
command #Submit:start|function:string = (actionSubmit);
