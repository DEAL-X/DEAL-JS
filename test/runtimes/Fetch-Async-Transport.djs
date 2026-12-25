// Async Fetch runtime test: fetchAsync against an isolated local file and cleanup after settlement.
use /deal/web;
use /deal/data/file;
use /deal/data/temporary;

{
    const _test_name = local.name(".");
    log.subject(`${_test_name} RUNTIME TEST STARTED!`);

    const file = new File by Temporary.path("DEAL-Runtime-Fetch-Async-" + Date.now() + ".txt", "utf8");
    const payload = "DEAL asynchronous local Fetch transport";
    file.write(payload);

    Will fetchAsync(file.path);
    then begin:
        if (!argument.ok || argument.status !== 200 || argument.text() !== payload)
            throw new Error("fetchAsync did not return the expected local-file response.");
        log.success(`${_test_name} runtime test passed!`);
    end;
    otherwise begin:
        log.error(`${_test_name}: ${its?.message || its}`);
    end;
    anyway begin:
        file.delete();
    end;
}
