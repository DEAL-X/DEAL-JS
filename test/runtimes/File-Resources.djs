// File runtime test: File and Local resource operations using an isolated temporary path.
use /deal/data/file;
use /deal/data/local;
use /deal/data/temporary;

{
    const _test_name = local.name(".");
    log.subject(`${_test_name} RUNTIME TEST STARTED!`);

    const path = Temporary.path("DEAL-Runtime-File-" + Date.now() + ".txt");
    const file = new File by path, "utf8";

    try {
        if (!file.create() || !file.exists || !Local.exists(path))
            throw new Error("File creation or Local.exists failed.");

        file.write("first");
        file.append("second");
        if (file.count !== 2 || file.line(0) !== "first" || file.line(1) !== "second")
            throw new Error("File write, append, line, or count operations failed.");

        file.line(1, "updated");
        if (file.line(1) !== "updated")
            throw new Error("File.line did not update the requested line.");

        file.prepend("zero");
        const lines = Make.arrayForce(file.lines);
        if (lines.length !== 3 || lines[0] !== "zero" || lines[2] !== "updated")
            throw new Error("File.prepend or File.lines failed.");

        file.records = [{ id: 1, name: "Ada" }, { id: 2, name: "Grace" }];
        const second = file.record(1);
        const found = file.find({ id: 1 });
        if (file.count !== 2 || second.id !== 2 || found.id !== 1)
            throw new Error("Structured file records or object-query search failed.");

        if (Local.read(path) == null || Local.name(path) == null || Local.entity(path) == null)
            throw new Error("Local resource inspection/read operations failed.");

        file.clear();
        if (file.read() !== "" || file.count !== 0)
            throw new Error("File.clear did not empty the resource.");

        log.success(`${_test_name} runtime test passed!`);
    } catch (error) {
        log.error(`${_test_name}: ${error.message || error}`);
        throw error;
    } finally {
        file.delete();
    }
}
