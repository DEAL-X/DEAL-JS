use /deal/query;

// Resolve a selector, a single element, or an array-like DOM collection.
command actionElements(value) {
    if (value == null) return [];
    if (typeof value === "string") return all(value);
    if (typeof value.dispatchEvent === "function") return [value];

    const length = Number(value.length);
    if (Number.isSafeInteger(length) && length >= 0 && length <= 100000) {
        const result = [];
        for (let index = 0; index < length; index++)
            result.push(value[index]);
        return result;
    }

    try {
        if (typeof value !== "string" && typeof value[Symbol.iterator] === "function")
            return Array.from(value);
    } catch (error) {
        // Remote DOM proxies may not expose a host-side iterator.
    }

    return [];
}

// Dispatch a DOM event in the element's own document/window context.
command actionTrigger(eventName, elems, options = {}) {
    const targets = actionElements(elems);
    const results = [];
    const mouseEvents = /^(click|dblclick|mousedown|mouseup|mouseover|mouseout|mouseenter|mouseleave|mousemove|contextmenu)$/;
    const keyboardEvents = /^(keydown|keyup|keypress)$/;
    const standardEvents = /^(input|change|submit|focus|blur|reset|invalid)$/;

    for (const element of targets) {
        if (element == null || typeof element.dispatchEvent !== "function") continue;

        const document = element.ownerDocument || (element.nodeType === 9 ? element : null);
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

// Use the element's native click method so links, buttons, and form controls
// perform their browser-default behavior (not merely receive a synthetic event).
command actionClick() {
    const results = [];
    for (const element of actionElements(arguments[0])) {
        if (element != null && typeof element.click === "function")
            results.push(element.click());
    }
    return results;
}

command actionDblclick() {
    return actionTrigger("dblclick", ...arguments);
}

command actionHover() {
    const entered = actionTrigger("mouseenter", ...arguments);
    const left = actionTrigger("mouseleave", ...arguments);
    return { entered: entered, left: left };
}

command actionEnter() {
    return actionTrigger("mouseenter", ...arguments);
}

command actionLeave() {
    return actionTrigger("mouseleave", ...arguments);
}

command actionFocus() {
    const results = [];
    for (const element of actionElements(arguments[0])) {
        if (element != null && typeof element.focus === "function")
            results.push(element.focus());
    }
    return results;
}

command actionBlur() {
    const results = [];
    for (const element of actionElements(arguments[0])) {
        if (element != null && typeof element.blur === "function")
            results.push(element.blur());
    }
    return results;
}

command actionChange() {
    return actionTrigger("change", ...arguments);
}

command actionInput() {
    return actionTrigger("input", ...arguments);
}

command actionSubmit() {
    const results = [];
    for (const element of actionElements(arguments[0])) {
        if (element == null) continue;
        const form = element.tagName && String(element.tagName).toLowerCase() === "form"
            ? element
            : element.form || null;

        if (form != null && typeof form.requestSubmit === "function") {
            results.push(form === element
                ? form.requestSubmit()
                : form.requestSubmit(element));
        } else if (form != null && typeof form.dispatchEvent === "function") {
            results.push(...actionTrigger("submit", form, arguments[1]));
        } else if (typeof element.dispatchEvent === "function") {
            results.push(...actionTrigger("submit", element, arguments[1]));
        }
    }
    return results;
}

// Register natural-language verbs using the same function-backed Start
// instruction pattern as the query module's "select one" and "select all".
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
