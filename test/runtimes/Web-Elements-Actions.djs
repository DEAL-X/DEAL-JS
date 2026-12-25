// Web runtime test: element construction, CSS selectors, and DOM event/action commands.
use /deal/web;
use /deal/query;

{
    const _test_name = local.name(".");
    log.subject(`${_test_name} RUNTIME TEST STARTED!`);

    const page = browser.page;
    page.Load("about:blank");

    try {
        const document = page.window.document;
        document.body.innerHTML =
            '<main><h1>DEAL Runtime</h1><ul><li id="first">One</li><li id="second">Two</li></ul><input id="value"><form id="form"></form></main>';

        const headings = all("h1", document);
        const firstItem = one("#first", document);
        const items = all("li", document);
        if (headings.length !== 1 || headings[0].innerText !== "DEAL Runtime" ||
            firstItem == null || firstItem.innerText !== "One" || items.length !== 2)
            throw new Error("CSS all/one selection against the browser document failed.");

        const xpathHeadings = all("//h1", document);
        if (xpathHeadings.length !== 1 || xpathHeadings[0].innerText !== "DEAL Runtime")
            throw new Error("XPath selection against the browser document failed.");

        const created = Elements({ tag: "button", id: "deal-action", text: "Run" });
        if (created.length !== 1 || created[0].id !== "deal-action")
            throw new Error("Elements did not convert a data descriptor into an HTML element.");
        document.body.appendChild(created[0]);

        const markup = Elements("<section id='generated'><p>Generated</p></section>", document);
        if (markup.length !== 1 || markup[0].id !== "generated")
            throw new Error("Elements.fromHTML did not parse markup.");
        document.body.appendChild(markup[0]);

        const dispatched = trigger("click", created);
        if (dispatched.length !== 1)
            throw new Error("trigger did not dispatch an event to the selected element.");

        click(created);
        dblclick(created);
        hover(created);
        enter(created);
        leave(created);

        const field = one("#value", document);
        field.value = "DEAL";
        input(field);
        change(field);
        focus(field);
        blur(field);

        const form = one("#form", document);
        page.evaluate("document.querySelector('#form').addEventListener('submit', event => event.preventDefault());");
        const submitted = submit(form);
        if (submitted.length !== 1)
            throw new Error("The submit action did not dispatch a form submission.");

        if (field.value !== "DEAL" || one("#generated p", document).innerText !== "Generated")
            throw new Error("DOM action helpers or generated element access failed.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    } finally {
        page.Close();
    }
}
