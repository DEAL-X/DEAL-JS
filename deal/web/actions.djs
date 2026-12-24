command trigger(eventName, elements, options = {}) {
    return each(elements, (el) => {
        if (!(el instanceof application.Engine.Browser.page.window.Element)) return;
        const opts = Object.assign({
            bubbles: true,
            cancelable: true,
            composed: true
        }, options);

        let evt;
        if (/^(click|dblclick|mousedown|mouseup|mouseover|mouseout|mouseenter|mouseleave)$/.test(eventName))
            evt = new application.Engine.Browser.page.window.MouseEvent(eventName, opts);
        else if (/^(keydown|keyup|keypress)$/.test(eventName))
            evt = new application.Engine.Browser.page.window.KeyboardEvent(eventName, opts);
        else evt = new application.Engine.Browser.page.window.CustomEvent(eventName, opts);
        el.dispatchEvent(evt);
    });
}

command click() {
    return trigger('click', ...arguments);
}
command dblclick() {
    return trigger('dblclick', ...arguments);
}
command hover() {
    return trigger('mouseenter', ...arguments).trigger('mouseleave', ...arguments);
}
command enter() {
    return trigger('mouseenter', ...arguments);
}
command leave() {
    return trigger('mouseleave', ...arguments);
}
command focus() {
    return trigger('focus', ...arguments);
}
command blur() {
    return trigger('blur', ...arguments);
}
command change() {
    return trigger('change', ...arguments);
}
command input() {
    return trigger('input', ...arguments);
}
command submit() {
    return trigger('submit', ...arguments);
}