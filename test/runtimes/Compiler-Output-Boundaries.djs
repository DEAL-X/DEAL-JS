// Runtime regression: complete-file wrapper, template fragments, and trailing comments.
use /deal/core;

{
    try {
        if (global !== globalThis)
            throw new Error("The complete source file did not receive globalThis as its global parameter.");

        function makeLabel(value, suffix = "!") => value + suffix;
        command runtimeTemplateCommand(value) => "command:" + value;

        const name = "DEAL";
        const plain = `Hello ${name}!`;
        const invoked = `Label: ${makeLabel by name, suffix: "?"}`;
        const commandValue = `Result: ${runtimeTemplateCommand by name}`;
        const arithmetic = `Sum: ${1 + 2 + 3}`;

        if (plain !== "Hello DEAL!" ||
            invoked !== "Label: DEAL?" ||
            commandValue !== "Result: command:DEAL" ||
            arithmetic !== "Sum: 6")
            throw new Error("A template-literal substitution did not evaluate as a JavaScript expression.");

        if (globalThis.runtimeTemplateCommand !== runtimeTemplateCommand)
            throw new Error("A function command declared in the file was not attached to globalThis.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    }
}

// This terminal comment is intentional: the generated wrapper must be on a new line.
