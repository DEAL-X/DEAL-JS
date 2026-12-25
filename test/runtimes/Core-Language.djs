// Core DEAL language runtime test: declarations, loops, operators, commands, classes, and exceptions.
use /deal/core;

{
    const _test_name = local.name(".");
    log.subject(`${_test_name} RUNTIME TEST STARTED!`);

    try {
        Consider values be [1, 2, 3];
        Consider total be 0;

        For each value of values,
            total = total + value;

        if (total !== 6)
            throw new Error("FOR EACH did not iterate over the complete collection.");

        if (!(true and !false) || !(false or true))
            throw new Error("DEAL logical aliases AND/OR did not compile correctly.");

        const withValues = [1 with 2 with 3];
        if (JSON.stringify(withValues) !== "[1,2,3]")
            throw new Error("The WITH comma alias did not separate values.");

        function multiply(value, factor = 2) => value * factor;
        if (multiply(4) !== 8 || multiply(4, 3) !== 12)
            throw new Error("Function declarations or default parameters failed.");

        command runtimeCoreAdd(a = 0, b = 0) => a + b;
        if (runtimeCoreAdd(a: 4, b: 5) !== 9)
            throw new Error("A DEAL function command did not preserve named arguments.");

        class RuntimePoint {
            constructor(x, y) {
                this.x = x;
                this.y = y;
            }
            magnitudeSquared() {
                return this.x * this.x + this.y * this.y;
            }
        }

        const point = new RuntimePoint by 3, 4;
        if (point.magnitudeSquared() !== 25)
            throw new Error("Class construction or instance methods failed.");

        let caught = false;
        let finalized = false;
        try {
            throw new Error("runtime-check");
        } catch (error) {
            caught = error.message === "runtime-check";
        } finally {
            finalized = true;
        }

        if (!caught || !finalized)
            throw new Error("TRY/CATCH/FINALLY did not preserve JavaScript exception semantics.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    }
}
