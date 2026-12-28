// Runtime test: DEAL command, action, function, and free-definition accessibility.
use /deal/core;

{
    try {
        globalThis.name = { space: {} };

        let actionCount = 0;
        # myDefaultAction actionCount = actionCount + 1;
        public # myPublicAction actionCount = actionCount + 1;
        internal # myInternalAction actionCount = actionCount + 1;
        protected # myProtectedAction actionCount = actionCount + 1;
        private # myPrivateAction actionCount = actionCount + 1;

        if (actionCount !== 5)
            throw new Error("All five action accessibility forms must execute immediately.");
        if (global.myDefaultAction !== myDefaultAction ||
            globalThis.myPublicAction !== myPublicAction ||
            global.myInternalAction !== myInternalAction ||
            myProtectedAction !== globalThis.myProtectedAction ||
            this.myPrivateAction !== myPrivateAction)
            throw new Error("An action command used the wrong accessibility target.");

        myDefaultAction;
        myPublicAction;
        myInternalAction;
        myProtectedAction;
        myPrivateAction;
        if (actionCount !== 10)
            throw new Error("An action command was not callable after its immediate execution.");

        command defaultCMD_1(value = 0) => value + 1;
        public command publicCMD_1(value = 0) => value + 3;
        internal command internalCMD_1(value = 0) => value + 2;
        protected command protectedCMD_1(value = 0) => value + 2;
        private command privateCMD_1(value = 0) => value + 2;

        if (global.defaultCMD_1(4) !== 5 ||
            globalThis.publicCMD_1(4) !== 7 ||
            global.internalCMD_1(4) !== 6 ||
            protectedCMD_1(4) !== 6 ||
            this.privateCMD_1(4) !== 6)
            throw new Error("A command function did not preserve its value or accessibility.");

        command async * defaultCMD_2(value = 0) => value + 1;
        public async * command publicCMD_2(value = 0) => value + 3;
        internal async * command internalCMD_2(value = 0) => value + 2;
        protected async * command protectedCMD_2(value = 0) => value + 2;
        private async * command privateCMD_2(value = 0) => value + 2;

        if (global.defaultCMD_2(4).next().value !== 5 ||
            globalThis.publicCMD_2(4).next().value !== 7 ||
            global.internalCMD_2(4).next().value !== 6 ||
            protectedCMD_2(4).next().value !== 6 ||
            this.privateCMD_2(4).next().value !== 6)
            throw new Error("An async generator command did not preserve its declaration or accessibility.");

        command async * name.space.defaultCMD_3(value = 0) => value + 1;
        public async * command name.space.publicCMD_3(value = 0) => value + 3;
        internal async * command name.space.internalCMD_3(value = 0) => value + 2;
        protected async * command name.space.protectedCMD_3(value = 0) => value + 2;
        private async * command name.space.privateCMD_3(value = 0) => value + 2;

        if (global.name.space.defaultCMD_3(4).next().value !== 5 ||
            globalThis.name.space.publicCMD_3(4).next().value !== 7 ||
            global.name.space.internalCMD_3(4).next().value !== 6 ||
            name.space.protectedCMD_3(4).next().value !== 6 ||
            this.name.space.privateCMD_3(4).next().value !== 6)
            throw new Error("A namespace-qualified async generator command used the wrong target.");

        command defaultSettings = { mode: "default" };
        public command publicSettings = { mode: "public" };
        internal command internalSettings = { mode: "internal" };
        protected command protectedSettings = { mode: "protected" };
        private command privateSettings = { mode: "private" };

        if (global.defaultSettings.mode !== "default" ||
            globalThis.publicSettings.mode !== "public" ||
            global.internalSettings.mode !== "internal" ||
            protectedSettings.mode !== "protected" ||
            this.privateSettings.mode !== "private")
            throw new Error("A command object definition used the wrong accessibility target.");

        command name.space.defaultSettings = { mode: "default" };
        public command name.space.publicSettings = { mode: "public" };
        internal command name.space.internalSettings = { mode: "internal" };
        protected command name.space.protectedSettings = { mode: "protected" };
        private command name.space.privateSettings = { mode: "private" };

        if (global.name.space.defaultSettings.mode !== "default" ||
            globalThis.name.space.publicSettings.mode !== "public" ||
            global.name.space.internalSettings.mode !== "internal" ||
            name.space.protectedSettings.mode !== "protected" ||
            this.name.space.privateSettings.mode !== "private")
            throw new Error("A namespace-qualified command object used the wrong accessibility target.");

        function defaultFunction(value = 0) => value + 1;
        public function publicFunction(value = 0) => value + 2;
        internal function internalFunction(value = 0) => value + 3;
        protected function protectedFunction(value = 0) => value + 4;
        private function privateFunction(value = 0) => value + 5;

        if (this.defaultFunction(1) !== 2 ||
            globalThis.publicFunction(1) !== 3 ||
            global.internalFunction(1) !== 4 ||
            protectedFunction(1) !== 5 ||
            this.privateFunction(1) !== 6)
            throw new Error("A non-command function did not use private-by-default accessibility.");

        function name.space.defaultFunction(value = 0) => value + 1;
        public function name.space.publicFunction(value = 0) => value + 2;
        internal function name.space.internalFunction(value = 0) => value + 3;
        protected function name.space.protectedFunction(value = 0) => value + 4;
        private function name.space.privateFunction(value = 0) => value + 5;

        if (this.name.space.defaultFunction(1) !== 2 ||
            globalThis.name.space.publicFunction(1) !== 3 ||
            global.name.space.internalFunction(1) !== 4 ||
            name.space.protectedFunction(1) !== 5 ||
            this.name.space.privateFunction(1) !== 6)
            throw new Error("A namespace-qualified function did not use the correct accessibility target.");

        Consider defaultFreeValue be 1;
        Public consider publicFreeValue be 2;
        Internal consider internalFreeValue be 3;
        Protected consider protectedFreeValue be 4;
        Private consider privateFreeValue be 5;

        if (this.defaultFreeValue !== 1 ||
            globalThis.publicFreeValue !== 2 ||
            global.internalFreeValue !== 3 ||
            protectedFreeValue !== 4 ||
            this.privateFreeValue !== 5)
            throw new Error("A free variable definition did not use private-by-default accessibility.");

        Consider name.space.defaultFreeValue be 1;
        Public consider name.space.publicFreeValue be 2;
        Internal consider name.space.internalFreeValue be 3;
        Protected consider name.space.protectedFreeValue be 4;
        Private consider name.space.privateFreeValue be 5;

        if (this.name.space.defaultFreeValue !== 1 ||
            globalThis.name.space.publicFreeValue !== 2 ||
            global.name.space.internalFreeValue !== 3 ||
            name.space.protectedFreeValue !== 4 ||
            this.name.space.privateFreeValue !== 5)
            throw new Error("A namespace-qualified free definition used the wrong accessibility target.");

        // Explicit modifiers must apply to one declaration only.
        command commandAfterPrivate(value = 0) => value + 8;
        function functionAfterPrivate(value = 0) => value + 9;
        if (global.commandAfterPrivate(1) !== 9 ||
            this.functionAfterPrivate(1) !== 10)
            throw new Error("An accessibility modifier leaked into the next declaration.");

        // Explicit let/const/var declarations retain their JavaScript declaration semantics.
        Consider let explicitLexicalValue be 21;
        if (explicitLexicalValue !== 21)
            throw new Error("An explicit lexical declaration was changed by accessibility handling.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    }
}