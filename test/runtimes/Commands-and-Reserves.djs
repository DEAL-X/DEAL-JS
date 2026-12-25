// Command/reserve runtime test: action, function, definition, and delegation commands plus reserve aliases.
use /deal/core;

{
    const _test_name = local.name(".");
    log.subject(`${_test_name} RUNTIME TEST STARTED!`);

    try {
        let actionCount = 0;
        # runtimeActionCommand actionCount = actionCount + 1;
        if (actionCount !== 1)
            throw new Error("An action command did not execute immediately after definition.");

        runtimeActionCommand;
        if (actionCount !== 2)
            throw new Error("An action command could not be invoked again by its name.");

        command runtimeFunctionCommand(value = 0) => value * 2;
        if (RUNTIMEFUNCTIONCOMMAND(value: 4) !== 8)
            throw new Error("A function command was not resolved case-insensitively.");

        command RuntimeDefinitionCommand = { value: 7, label: "DEAL" };
        if (RUNTIMEDEFINITIONCOMMAND.value !== 7 ||
            RUNTIMEDEFINITIONCOMMAND.label !== "DEAL")
            throw new Error("A definition command did not expose its object properties.");

        const #runtimeDelegatedValue = "delegated";
        if (RUNTIMEDELEGATEDVALUE !== "delegated")
            throw new Error("An acceptor-prefixed declaration did not create a case-insensitive delegation.");

        reserve runtimeAlias as "runtimeAliasTarget";
        const runtimeAliasTarget = 42;
        if (runtimeAlias !== 42)
            throw new Error("A custom reserved-word replacement was not applied.");

        reserve please;
        const please runtimeNoiseValue = 11;
        if (runtimeNoiseValue !== 11)
            throw new Error("A custom noise word was not ignored by the parser.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    }
}
