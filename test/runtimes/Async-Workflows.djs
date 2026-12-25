// Async runtime test: WILL Promise continuations and STAY waiting for a host .NET Task.
use /deal/core;

{
    const _test_name = local.name(".");
    log.subject(`${_test_name} RUNTIME TEST STARTED!`);

    try {
        const delay = Core.System.Threading.Tasks.Task.Delay(20);
        stay(() => delay);

        let promiseValue = null;
        Will Promise.resolve("DEAL");
        then begin:
            promiseValue = argument;
        end;
        otherwise begin:
            log.error(its);
        end;
        anyway begin:
            if (promiseValue === "DEAL")
                log.success(`${_test_name} WILL Promise continuation passed!`);
            else
                Log.error(`${_test_name} WILL Promise continuation did not produce the expected value.`);
        end;

        log.success(`${_test_name} STAY host Task wait passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    }
}
