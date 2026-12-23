use /deal/make;
use /deal/query/accept;

// File represents a resource and keeps its metadata, content, record,
// encryption, query, and file-operation APIs together.
command File = class File {
    constructor(path = null, encoding = null, sequential = true) {
        this._path = path;
        this.encoding = encoding;
        this.sequential = sequential;
        this.key = Core?.System?.Environment?.MachineName;
        this.method = "AES-256-CBC-HMAC-SHA256";
    }

    static _cryptography() {
        if (typeof host === "undefined" || host == null || typeof host.type !== "function")
            throw new Error("Encrypted File operations require ClearScript ExtendedHostFunctions exposed as 'host'.");
        return Core.MiMFa.Core.Cryptographies.FileCryptograph;
    }

    static _parseLine(line) {
        try {
            const value = JSON.parse(line);
            if (value !== null && (typeof value === "object" || Array.isArray(value))) return value;
        } catch (error) {}
        return line;
    }

    get path() {
        return this._path ?? Temporary.path();
    }
    set path(newPath) {
        application.Engine.Resource.Move(this.path, newPath);
        this._path = newPath;
    }

    get directory() {
        return application.Engine.Resource.Entity(this.path).Directory;
    }
    set directory(value) {
        this.path = application.Engine.Resource.Resolve(application.Engine.Resource.Combine(value, this.fullname));
    }

    get fullname() {
        return application.Engine.Resource.Entity(this.path).FullName;
    }
    set fullname(newName) {
        this.path = application.Engine.Resource.Combine(this.directory, newName);
    }

    get name() {
        return application.Engine.Resource.Entity(this.path).Name;
    }
    set name(newName) {
        this.fullname = newName + this.extension;
    }

    get extension() {
        return application.Engine.Resource.Entity(this.path).Extension;
    }
    set extension(newExtension) {
        this.fullname = this.name + newExtension;
    }

    get count() {
        return Make.array(application.Engine.Resource.GetFileLines(this.path, this.encoding)).length;
    }
    set count(length) {
        const current = this.count;
        if (length > current) {
            while (length-- > current)
                application.Engine.Resource.AppendFileLine(this.path, "", this.encoding);
        } else {
            return application.Engine.Resource.SetFileLines(
                this.path,
                Make.array(application.Engine.Resource.GetFileLines(this.path, this.encoding)).slice(0, length),
                this.encoding
            );
        }
    }

    get exists() {
        return application.Engine.Resource.Exists(this.path);
    }
    set exists(stay) {
        if (stay) {
            if (!application.Engine.Resource.Exists(this.path))
                application.Engine.Resource.Create(this.path);
        } else {
            application.Engine.Resource.Delete(this.path);
        }
    }

    get contents() {
        const file = this;
        return (function* () {
            for (const content of application.Engine.Resource.GetFileContents(file.path))
                yield content;
        })();
    }
    set contents(value) {
        return application.Engine.Resource.SetFileContents(this.path, value);
    }

    get records() {
        const file = this;
        return (function* () {
            for (const line of application.Engine.Resource.GetFileLines(file.path, file.encoding))
                yield File._parseLine(line);
        })();
    }
    set records(values) {
        return application.Engine.Resource.SetFileLines(
            this.path,
            Make.array(values).map(Make.string),
            this.encoding
        );
    }

    get lines() {
        const file = this;
        return (function* () {
            for (const line of application.Engine.Resource.GetFileLines(file.path, file.encoding))
                yield line;
        })();
    }
    set lines(values) {
        return application.Engine.Resource.SetFileLines(
            this.path,
            Make.array(values).map(value => Make.string(value)),
            this.encoding
        );
    }

    line(index, value = null) {
        if (value === null)
            return application.Engine.Resource.GetFileLine(this.path, index, this.encoding);
        return application.Engine.Resource.SetFileLine(this.path, index, Make.string(value), this.encoding);
    }

    record(index, value = null) {
        if (value === null)
            return File._parseLine(this.line(index));
        return this.line(index, value);
    }

    create(value = "") {
        if (!application.Engine.Resource.Exists(this.path))
            application.Engine.Resource.SetFileText(this.path, Make.string(value));
        return application.Engine.Resource.Exists(this.path);
    }

    clear() {
        return application.Engine.Resource.SetFileText(this.path, "", this.encoding);
    }

    read() {
        return application.Engine.Resource.GetFileText(this.path, this.encoding);
    }

    write(value = null) {
        return application.Engine.Resource.SetFileText(this.path, Make.string(value), this.encoding);
    }

    encrypt() {
        return this.encryptWrite(this.read());
    }

    decrypt() {
        return this.write(this.decryptRead());
    }

    encryptWrite(value = "") {
        return this.write(File._cryptography().Encrypt(Make.string(value), this.key, this.method));
    }

    decryptRead() {
        const ciphertext = this.read();
        if (ciphertext == null || ciphertext === "") return ciphertext;
        return File._cryptography().Decrypt(Make.string(ciphertext), this.key, this.method);
    }

    prepend(value = null) {
        if (this.sequential)
            return application.Engine.Resource.PrependFileLine(this.path, Make.string(value), this.encoding);
        return application.Engine.Resource.PrependFileText(this.path, Make.string(value), this.encoding);
    }

    append(value = null) {
        if (this.sequential)
            return application.Engine.Resource.AppendFileLine(this.path, Make.string(value), this.encoding);
        return application.Engine.Resource.AppendFileText(this.path, Make.string(value), this.encoding);
    }

    find(query) {
        for (const result of this.search(query)) return result;
        return null;
    }

    first(query = null) {
        for (const result of this.search(query)) return result;
        return null;
    }

    last(query = null) {
        let result = null;
        for (const item of this.search(query)) result = item;
        return result;
    }

    *search(query = null, forward = true) {
        const textQuery = ((typeof query === "string" && !Accept.isXPath(query)) || query instanceof RegExp);
        const lines = forward
            ? application.Engine.Resource.GetFileLines(this.path, this.encoding)
            : Make.array(application.Engine.Resource.GetFileLines(this.path, this.encoding)).reverse();

        for (const line of lines) {
            if (query === null || query === undefined) {
                yield line;
                continue;
            }

            const value = textQuery ? line : File._parseLine(line);
            if (Accept(value, query)) yield value;
        }
    }

    move(destination = null, overwrite = false) {
        if (!destination) return false;
        return application.Engine.Resource.Move(this.path, destination, overwrite);
    }

    copy(source = null, destination = null, overwrite = false) {
        if (!destination) return false;
        return application.Engine.Resource.Copy(this.path, destination, overwrite);
    }

    rename(newName = null, overwrite = false) {
        if (!newName) return false;
        return application.Engine.Resource.Rename(this.path, newName, overwrite);
    }

    delete() {
        return application.Engine.Resource.Delete(this.path);
    }

    entity() {
        return application.Engine.Resource.Entity(this.path);
    }

    toString() {
        return this.text;
    }

    get text() {
        return application.Engine.Resource.GetFileText(this.path, this.encoding);
    }
    set text(value) {
        return application.Engine.Resource.SetFileText(this.path, value, this.encoding);
    }
};