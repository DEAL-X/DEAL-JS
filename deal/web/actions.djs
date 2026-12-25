use /deal/query;

// Resolve a selector, a single element, or an array-like DOM collection.
function elements(value) {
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
command trigger(eventName, elems, options = {}) {
    const targets = elements(elems);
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
command click() {
    const results = [];
    for (const element of elements(arguments[0])) {
        if (element != null && typeof element.click === "function")
            results.push(element.click());
    }
    return results;
}

command dblclick() {
    return trigger("dblclick", ...arguments);
}

command hover() {
    const entered = trigger("mouseenter", ...arguments);
    const left = trigger("mouseleave", ...arguments);
    return { entered: entered, left: left };
}

command enter() {
    return trigger("mouseenter", ...arguments);
}

command leave() {
    return trigger("mouseleave", ...arguments);
}

command focus() {
    const results = [];
    for (const element of elements(arguments[0])) {
        if (element != null && typeof element.focus === "function")
            results.push(element.focus());
    }
    return results;
}

command blur() {
    const results = [];
    for (const element of elements(arguments[0])) {
        if (element != null && typeof element.blur === "function")
            results.push(element.blur());
    }
    return results;
}

command change() {
    return trigger("change", ...arguments);
}

command input() {
    return trigger("input", ...arguments);
}

command submit() {
    const results = [];
    for (const element of elements(arguments[0])) {
        if (element == null) continue;
        const form = element.tagName && String(element.tagName).toLowerCase() === "form"
            ? element
            : element.form || null;

        if (form != null && typeof form.requestSubmit === "function") {
            results.push(form === element
                ? form.requestSubmit()
                : form.requestSubmit(element));
        } else if (form != null && typeof form.dispatchEvent === "function") {
            results.push(...trigger("submit", form, arguments[1]));
        } else if (typeof element.dispatchEvent === "function") {
            results.push(...trigger("submit", element, arguments[1]));
        }
    }
    return results;
}

// Register natural-language DEAL instructions. The function aliases above
// are implementation helpers; these declarations make the verbs executable
// as DEAL commands such as: click on one a#pnnext.
command #Trigger:start () { return trigger(...arguments); }
command #Click:start () { return click(...arguments); }
command #DblClick:start () { return dblclick(...arguments); }
command #Hover:start () { return hover(...arguments); }
command #Enter:start () { return enter(...arguments); }
command #Leave:start () { return leave(...arguments); }
command #Focus:start () { return focus(...arguments); }
command #Blur:start () { return blur(...arguments); }
command #Change:start () { return change(...arguments); }
command #Input:start () { return input(...arguments); }
command #Submit:start () { return submit(...arguments); }
