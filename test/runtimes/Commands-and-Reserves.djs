// Command/reserve runtime test: action, function, definition, and delegation commands plus reserve aliases.
use /deal/core;

{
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

        if (globalThis.runtimeActionCommand !== runtimeActionCommand)
            throw new Error("An action command was not attached to the global object.");

        private # runtimePrivateActionCommand actionCount = actionCount + 1;
        if (Object.prototype.hasOwnProperty.call(globalThis, "runtimePrivateActionCommand"))
            throw new Error("A private action command leaked into the global object.");
        runtimePrivateActionCommand;
        if (actionCount !== 3)
            throw new Error("A private action command was not callable locally.");

        public # runtimePublicActionCommand actionCount = actionCount + 1;
        if (globalThis.runtimePublicActionCommand !== runtimePublicActionCommand)
            throw new Error("A public action command was not attached to the global object.");

        command runtimeGlobalFunction(value = 0) => value + 1;
        if (globalThis.runtimeGlobalFunction !== runtimeGlobalFunction ||
            globalThis.runtimeGlobalFunction(4) !== 5)
            throw new Error("A function command was not attached to the global object.");

        private command runtimePrivateFunction(value = 0) => value + 2;
        if (runtimePrivateFunction(3) !== 5 ||
            Object.prototype.hasOwnProperty.call(globalThis, "runtimePrivateFunction"))
            throw new Error("A private function command leaked into the global object.");

        command runtimeAfterPrivate(value = 0) => value + 4;
        if (globalThis.runtimeAfterPrivate !== runtimeAfterPrivate ||
            globalThis.runtimeAfterPrivate(1) !== 5)
            throw new Error("A command declared after a private command did not return to default global visibility.");

        public command runtimePublicFunction(value = 0) => value + 3;
        if (globalThis.runtimePublicFunction !== runtimePublicFunction ||
            globalThis.runtimePublicFunction(2) !== 5)
            throw new Error("A public function command was not attached to the global object.");

        command runtimeGlobalScalar = 12;
        if (globalThis.runtimeGlobalScalar !== 12 || runtimeGlobalScalar !== 12)
            throw new Error("A scalar command did not assign its value directly to the global object.");

        public command runtimePublicScalar = 13;
        if (globalThis.runtimePublicScalar !== 13 || runtimePublicScalar !== 13)
            throw new Error("A public scalar command did not assign its value directly to the global object.");

        command RuntimeGlobalDefinition = { value: 7 };
        if (globalThis.RuntimeGlobalDefinition !== RuntimeGlobalDefinition)
            throw new Error("A definition command was not attached to the global object.");

        private command RuntimePrivateDefinition = { value: 9 };
        if (RuntimePrivateDefinition.value !== 9 ||
            Object.prototype.hasOwnProperty.call(globalThis, "RuntimePrivateDefinition"))
            throw new Error("A private definition command leaked into the global object.");

        public command RuntimePublicDefinition = { value: 11 };
        if (globalThis.RuntimePublicDefinition !== RuntimePublicDefinition)
            throw new Error("A public definition command was not attached to the global object.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    }
}
