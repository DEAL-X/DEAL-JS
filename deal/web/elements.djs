use /deal/core;
use /deal/query;

// Normalize supported inputs into a flat array of HTML elements.
// Inputs may be elements, CSS selectors, HTML markup, documents, collections,
// or plain data values/descriptors that can be represented as HTML.
command Elements(value, source) {
    let root = source == null ? global["Elements"]["document"]() : source;
    let document = root == null ? global["Elements"]["document"]()
        : root.nodeType === 9 ? root
        : root.ownerDocument || global["Elements"]["document"]();

    if (value == null) return [];

    if (global["Elements"]["isElement"](value)) return [value];

    if (value.nodeType === 9) {
        let documentRoot = value.documentElement || value.body;
        return documentRoot != null ? [documentRoot] : [];
    }

    if (value.nodeType === 3 || value.nodeType === 4) {
        let text = document != null ? document.createElement("span") : null;
        if (text != null) text.textContent = value.textContent || value.nodeValue || "";
        return text != null ? [text] : [];
    }

    if (value.nodeType === 11 && value.children != null)
        return Array.from(value.children);

    if (typeof value === "string") {
        let markup = /^\s*</.test(value) && />\s*$/.test(value);
        if (markup) return global["Elements"]["fromHTML"](value, document);

        if (document != null && typeof document.querySelectorAll === "function") {
            try {
                let matches = all(value, root);
                if (matches != null && matches.length > 0) return Make.arrayTry(matches);
            } catch (error) {
                // A non-selector string is treated as text data below.
            }
        }

        return [global["Elements"]["fromData"](value, document)].filter(item => item != null);
    }

    if (global["Elements"]["isCollection"](value)) {
        let result = [];
        for (let item of Make.arrayTry(value)) {
            for (let element of Elements(item, root)) {
                if (result.indexOf(element) < 0) result.push(element);
            }
        }
        return result;
    }

    let element = global["Elements"]["fromData"](value, document);
    return element == null ? [] : [element];
}

// Return the active browser document without requiring a browser in non-browser hosts.
command Elements.document() {
    if (typeof browser === "undefined" || browser == null) return null;
    try {
        return browser.window.document || null;
    } catch (error) {
        return null;
    }
}

command Elements.isElement(value) {
    if (value == null || typeof value !== "object") return false;
    try {
        return value.nodeType === 1 && typeof value.dispatchEvent === "function";
    } catch (error) {
        return false;
    }
}

command Elements.isCollection(value) {
    if (value == null || typeof value === "string") return false;
    try {
        if (Array.isArray(value)) return true;
        if (typeof value[Symbol.iterator] === "function") return true;
        let length = Number(value.length);
        return Number.isSafeInteger(length) && length >= 0 && length <= 100000;
    } catch (error) {
        return false;
    }
}

// Parse markup into elements in the supplied document.
command Elements.fromHTML(markup, document) {
    if (document == null || typeof document.createElement !== "function") return [];
    let template = document.createElement("template");
    if (template.content != null) {
        template.innerHTML = String(markup);
        return Array.from(template.content.children || []);
    }

    let container = document.createElement("div");
    container.innerHTML = String(markup);
    return Array.from(container.children || []);
}

// Turn a data object into an HTML element descriptor.
// Supported fields: tag/tagName, text/textContent, html, attributes/attrs, className, id, value, children.
command Elements.fromData(value, document) {
    if (document == null || typeof document.createElement !== "function") return null;

    if (value == null) return null;
    if (global["Elements"]["isElement"](value)) return value;

    if (typeof value === "string" || typeof value === "number" || typeof value === "boolean") {
        let text = document.createElement("span");
        text.textContent = String(value);
        return text;
    }

    if (typeof value !== "object") return null;

    if (value.element != null) {
        let nested = Elements(value.element, document);
        return nested.length === 1 ? nested[0] : null;
    }

    if (value.html != null) {
        let parsed = global["Elements"]["fromHTML"](value.html, document);
        if (parsed.length === 1) return parsed[0];
        if (parsed.length > 1) {
            let group = document.createElement("div");
            for (let item of parsed) group.appendChild(item);
            return group;
        }
    }

    let tag = value.tagName || value.tag || "div";
    if (typeof tag !== "string" || !/^[a-z][a-z0-9-]*$/i.test(tag))
        tag = "div";

    let element = document.createElement(tag);

    if (value.id != null) element.id = String(value.id);
    if (value.className != null) element.className = String(value.className);

    let attributes = value.attributes || value.attrs;
    if (attributes != null && typeof attributes === "object") {
        for (let key of Object.keys(attributes)) {
            let attribute = attributes[key];
            if (attribute == null || typeof attribute === "object"
                || typeof element.setAttribute !== "function") continue;
            element.setAttribute(key, String(attribute));
        }
    }

    if (value.value != null && "value" in element)
        element.value = value.value;

    if (value.textContent != null || value.text != null || value.label != null) {
        element.textContent = String(
            value.textContent != null ? value.textContent
                : value.text != null ? value.text : value.label
        );
    } else if (value.children != null) {
        for (let child of Elements(value.children, document))
            element.appendChild(child);
    } else if (value.tag == null && value.tagName == null) {
        // Preserve otherwise-unrecognized data instead of returning an empty wrapper.
        try {
            let output = document.createElement("pre");
            output.textContent = JSON.stringify(value, null, 2);
            return output;
        } catch (error) {
            element.textContent = String(value);
        }
    }

    return element;
}