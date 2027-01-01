using MiMFa.Engine.DEAL.JS;
using MiMFa.Engine.Put;
using MiMFa.Engine.Model;
using MiMFa.Core.Resources;
using MiMFa.Net.Browsers;
using System.Reflection;
using System.Collections.Generic;

var addressOnly = args.Any(argument => argument.Equals("--resource-address-only", StringComparison.OrdinalIgnoreCase));
var updateExpects = args.Any(argument => argument.Equals("--update-expects", StringComparison.OrdinalIgnoreCase));
var rootArgument = args.FirstOrDefault(argument =>
    !argument.Equals("--resource-address-only", StringComparison.OrdinalIgnoreCase) &&
    !argument.Equals("--update-expects", StringComparison.OrdinalIgnoreCase));
var root = Path.GetFullPath(rootArgument ?? Directory.GetCurrentDirectory());
var inputDirectory = Path.Combine(root, "test", "inputs");
var outputDirectory = Path.Combine(root, "test", "outputs");
var expectDirectory = Path.Combine(root, "test", "expects");

Directory.CreateDirectory(outputDirectory);
Directory.CreateDirectory(expectDirectory);

var inputs = Directory.GetFiles(inputDirectory, "*.djs", SearchOption.TopDirectoryOnly)
    // Hidden handler configuration is a resource fixture, not a standalone compiler snapshot.
    .Where(path =>
        !Path.GetFileName(path).Equals("..djs", StringComparison.Ordinal) &&
        !Path.GetFileName(path).Equals(".djs", StringComparison.Ordinal)
    )
    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (inputs.Length == 0)
{
    Console.Error.WriteLine($"No .djs test inputs found in {inputDirectory}");
    return 1;
}

using var engine = new Engine();

var failed = 0;
try
{
    RunResourceAddressRegressionTests();
    Console.WriteLine("Universal resource address regression tests: PASS");
    RunNestedUseResolutionTests();
    Console.WriteLine("Nested source-relative USE regression tests: PASS");
    engine.Resource.ApplicationDirectory = root;
    var rootImportOutput = engine.Compile("use /deal/core;", null)?.Content ?? string.Empty;
    if (!rootImportOutput.Contains("Used", StringComparison.Ordinal))
        throw new InvalidOperationException("The compiler did not load a slash-prefixed application-root module address.");
    var coreAttachmentPath = Path.Combine(root, "DEAL", "core", "+deal.djs");
    var coreAttachmentOutput = engine.Compile(File.ReadAllText(coreAttachmentPath), coreAttachmentPath)?.Content ?? string.Empty;
    if (engine.Errors.Any() ||
        !coreAttachmentOutput.Contains("callable.toString()", StringComparison.Ordinal) ||
        coreAttachmentOutput.Contains("this..", StringComparison.Ordinal))
        throw new InvalidOperationException("The shared named-argument helper emitted malformed JavaScript. Output: " + coreAttachmentOutput);
    Console.WriteLine("Slash-prefixed USE and shared core attachment regressions: PASS");
}
catch (Exception error)
{
    failed++;
    Console.Error.WriteLine("Universal resource address regression tests: FAIL");
    Console.Error.WriteLine(error);
}

if (!addressOnly)
{
    try
    {
        using var localBindingEngine = new Engine();
        const string localBindingSource = @"
            private records = ""outer records"";
            private values = ""outer values"";
            function localBindingCheck() {
                let records = [];
                const values = [];
                records.push(1);
                values.push(2);
                return records.length + values.length;
            }
        ";
        var localBindingOutput = localBindingEngine.Compile(localBindingSource, null)?.Content ?? string.Empty;
        var compactLocalBindingOutput = System.Text.RegularExpressions.Regex.Replace(localBindingOutput, @"\s+", string.Empty);
        if (localBindingEngine.Errors.Any() ||
            !compactLocalBindingOutput.Contains("letrecords=[];", StringComparison.Ordinal) ||
            !compactLocalBindingOutput.Contains("constvalues=[];", StringComparison.Ordinal) ||
            !compactLocalBindingOutput.Contains("records.push(1)", StringComparison.Ordinal) ||
            !compactLocalBindingOutput.Contains("values.push(2)", StringComparison.Ordinal) ||
            compactLocalBindingOutput.Contains("this.records.push", StringComparison.Ordinal) ||
            compactLocalBindingOutput.Contains("this.values.push", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "Local JavaScript declarations were incorrectly resolved as private namespace members. Output: " +
                localBindingOutput + " Errors: " + string.Join(" | ", localBindingEngine.Errors));
        using var multiLocalBindingEngine = new Engine();
        const string multiLocalBindingSource = @"
            private open = ""outer open"";
            private quote = ""outer quote"";
            private escaped = ""outer escaped"";
            private index = 99;
            function multiLocalBindingCheck(signature) {
                const open = signature.indexOf(""("");
                let quote = """", escaped = false, index = 0;
                return open + quote.length + (escaped ? 1 : 0) + index;
            }
        ";
        var multiLocalBindingOutput = multiLocalBindingEngine.Compile(multiLocalBindingSource, null)?.Content ?? string.Empty;
        var compactMultiLocalBindingOutput = System.Text.RegularExpressions.Regex.Replace(multiLocalBindingOutput, @"\s+", string.Empty);
        int localFunctionStart = compactMultiLocalBindingOutput.IndexOf("this.multiLocalBindingCheck=function", StringComparison.Ordinal);
        int localFunctionEnd = localFunctionStart < 0 ? -1 : compactMultiLocalBindingOutput.IndexOf("}", localFunctionStart, StringComparison.Ordinal);
        var compactLocalFunction = localFunctionStart < 0 || localFunctionEnd < 0
            ? string.Empty
            : compactMultiLocalBindingOutput.Substring(localFunctionStart, localFunctionEnd - localFunctionStart);
        if (multiLocalBindingEngine.Errors.Any() ||
            !compactLocalFunction.Contains("constopen=signature.indexOf", StringComparison.Ordinal) ||
            !compactLocalFunction.Contains("letquote=\"\",escaped=false,index=0;", StringComparison.Ordinal) ||
            compactLocalFunction.Contains("this.open", StringComparison.Ordinal) ||
            compactLocalFunction.Contains("this.quote", StringComparison.Ordinal) ||
            compactLocalFunction.Contains("this.escaped", StringComparison.Ordinal) ||
            compactLocalFunction.Contains("this.index", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "Multi-variable JavaScript declarations or local references were rewritten as private members. Output: " +
                multiLocalBindingOutput + " Errors: " + string.Join(" | ", multiLocalBindingEngine.Errors));

        using var eachIdentifierEngine = new Engine();
        eachIdentifierEngine.Resource.ApplicationDirectory = root;
        const string eachIdentifierSource = @"
            use /deal/core;
            var each = function (arr, func = (o, i) => o) { return arr.map(func); };
            const result = each([1, 2], value => value + 1);
        ";
        var eachIdentifierOutput = eachIdentifierEngine.Compile(eachIdentifierSource, null)?.Content ?? string.Empty;
        var compactEachIdentifierOutput = System.Text.RegularExpressions.Regex.Replace(eachIdentifierOutput, @"\s+", string.Empty);
        if (eachIdentifierEngine.Errors.Any() ||
            !compactEachIdentifierOutput.Contains("vareach=function", StringComparison.Ordinal) ||
            !compactEachIdentifierOutput.Contains("=each([1,2]", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "The core noise-word reserve removed the JavaScript identifier 'each'. Output: " +
                eachIdentifierOutput + " Errors: " + string.Join(" | ", eachIdentifierEngine.Errors));
        using var sameScopeShadowEngine = new Engine();
        const string sameScopeShadowSource = @"
            private open = ""outer open"";
            const open = 1;
            return open;
        ";
        var sameScopeShadowOutput = sameScopeShadowEngine.Compile(sameScopeShadowSource, null)?.Content ?? string.Empty;
        var compactSameScopeShadowOutput = System.Text.RegularExpressions.Regex.Replace(sameScopeShadowOutput, @"\s+", string.Empty);
        if (sameScopeShadowEngine.Errors.Any() ||
            !compactSameScopeShadowOutput.Contains("constopen=1;", StringComparison.Ordinal) ||
            !compactSameScopeShadowOutput.Contains("returnopen;", StringComparison.Ordinal) ||
            compactSameScopeShadowOutput.Contains("constglobal.open", StringComparison.Ordinal) ||
            compactSameScopeShadowOutput.Contains("constthis.open", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "A local declaration did not shadow an accessibility registration in the same scope. Output: " +
                sameScopeShadowOutput + " Errors: " + string.Join(" | ", sameScopeShadowEngine.Errors));

        var nestedKeywords = new MiMFa.Engine.JavaScript.Keywords("", TokenType.Unknown, -1);
        nestedKeywords["scope"] = new MiMFa.Engine.JavaScript.Keywords("scope", TokenType.Unknown, -1);
        nestedKeywords.Set(TokenType.Keyword, 2, null, "scope", "Private",
            new KeyValuePair<string, string>("stale", "stale"));
        nestedKeywords.Set(TokenType.Keyword, 1, null, "scope", "Private",
            new KeyValuePair<string, string>("persistent", "persistent"));
        nestedKeywords.RemoveAll(2);
        if (nestedKeywords.GetDefinitions("scope", "stale").Any() ||
            !nestedKeywords.GetDefinitions("scope", "persistent").Any())
            throw new InvalidOperationException("Scoped keyword cleanup did not recursively remove only expired nested registrations.");

        using var accessorEngine = new Engine();
        const string accessorSource = @"
            private count = 0;
            class File {
                get count() { return this._count; }
                set count(length) { this._count = length; }
            }
        ";
        var accessorOutput = accessorEngine.Compile(accessorSource, null)?.Content ?? string.Empty;
        var compactAccessorOutput = System.Text.RegularExpressions.Regex.Replace(accessorOutput, @"\s+", string.Empty);
        if (accessorEngine.Errors.Any() ||
            !compactAccessorOutput.Contains("getcount(){", StringComparison.Ordinal) ||
            !compactAccessorOutput.Contains("setcount(length){", StringComparison.Ordinal) ||
            compactAccessorOutput.Contains("getthis.count", StringComparison.Ordinal) ||
            compactAccessorOutput.Contains("setthis.count", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "JavaScript getter/setter property names were rewritten as DEAL-accessible identifiers. Output: " +
                accessorOutput + " Errors: " + string.Join(" | ", accessorEngine.Errors));
        using var classMethodEngine = new Engine();
        const string classMethodSource = @"
            private first = null;
            class File {
                first(query = null) { return first(query); }
            }
        ";
        var classMethodOutput = classMethodEngine.Compile(classMethodSource, null)?.Content ?? string.Empty;
        var compactClassMethodOutput = System.Text.RegularExpressions.Regex.Replace(classMethodOutput, @"\s+", string.Empty);
        if (classMethodEngine.Errors.Any() ||
            !compactClassMethodOutput.Contains("first(query=null){", StringComparison.Ordinal) ||
            !compactClassMethodOutput.Contains("returnthis.first(query);", StringComparison.Ordinal) ||
            compactClassMethodOutput.Contains("this.first(query=null)", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "JavaScript class method names were rewritten as DEAL-accessible identifiers. Output: " +
                classMethodOutput + " Errors: " + string.Join(" | ", classMethodEngine.Errors));
        Console.WriteLine("JavaScript class method-name regression test: PASS");
        Console.WriteLine("JavaScript accessor-name regression test: PASS");
        Console.WriteLine("Multi-binding and reserved-noise JavaScript identifier regression tests: PASS");
        Console.WriteLine("Local binding shadowing compilation regression test: PASS");
    }
    catch (Exception error)
    {
        failed++;
        Console.Error.WriteLine("Local binding shadowing compilation regression test: FAIL");
        Console.Error.WriteLine(error);
    }

    try
    {
        using var automaticReturnEngine = new Engine();
        string automaticReturnOutput = automaticReturnEngine.Compile("const first = 1;\nfirst + 2;", null)?.Content ?? string.Empty;
        string compactAutomaticReturnOutput = System.Text.RegularExpressions.Regex.Replace(automaticReturnOutput, @"\s+", string.Empty);
        if (automaticReturnEngine.Errors.Any() ||
            !compactAutomaticReturnOutput.Contains("returnfirst+2;", StringComparison.Ordinal))
            throw new InvalidOperationException("The final top-level expression was not returned automatically. Output: " + automaticReturnOutput);

        string explicitReturnOutput = automaticReturnEngine.Compile("const first = 1;\nreturn first;", null)?.Content ?? string.Empty;
        string compactExplicitReturnOutput = System.Text.RegularExpressions.Regex.Replace(explicitReturnOutput, @"\s+", string.Empty);
        if (automaticReturnEngine.Errors.Any() ||
            System.Text.RegularExpressions.Regex.Matches(compactExplicitReturnOutput, @"return").Count != 1 ||
            !compactExplicitReturnOutput.Contains("returnfirst;", StringComparison.Ordinal))
            throw new InvalidOperationException("An explicit return was duplicated or changed. Output: " + explicitReturnOutput);

        string nestedReturnOutput = automaticReturnEngine.Compile(
            "function nestedReturn() { return 9; }\n5;", null)?.Content ?? string.Empty;
        string compactNestedReturnOutput = System.Text.RegularExpressions.Regex.Replace(nestedReturnOutput, @"\s+", string.Empty);
        if (automaticReturnEngine.Errors.Any() ||
            !compactNestedReturnOutput.Contains("return9;", StringComparison.Ordinal) ||
            !compactNestedReturnOutput.Contains("return5;", StringComparison.Ordinal))
            throw new InvalidOperationException("A nested function return incorrectly suppressed the outer automatic return. Output: " + nestedReturnOutput);

        string nestedScopesOutput = automaticReturnEngine.Compile(
            "const holder = { getValue() { return 9; } };\nconst callback = () => { return 8; };\n5;", null)?.Content ?? string.Empty;
        string compactNestedScopesOutput = System.Text.RegularExpressions.Regex.Replace(nestedScopesOutput, @"\s+", string.Empty);
        if (automaticReturnEngine.Errors.Any() ||
            !compactNestedScopesOutput.Contains("return9;", StringComparison.Ordinal) ||
            !compactNestedScopesOutput.Contains("return8;", StringComparison.Ordinal) ||
            !compactNestedScopesOutput.Contains("return5;", StringComparison.Ordinal))
            throw new InvalidOperationException("Nested object-method or arrow-function returns incorrectly suppressed the outer automatic return. Output: " + nestedScopesOutput);

        string functionOnlyOutput = automaticReturnEngine.Compile(
            "function onlyFunction() { return 1; }", null)?.Content ?? string.Empty;
        string compactFunctionOnlyOutput = System.Text.RegularExpressions.Regex.Replace(functionOnlyOutput, @"\s+", string.Empty);
        if (automaticReturnEngine.Errors.Any() ||
            compactFunctionOnlyOutput.Contains("returnthis.onlyFunction", StringComparison.Ordinal))
            throw new InvalidOperationException("A function declaration was incorrectly returned as the outer program result. Output: " + functionOnlyOutput);

        string declarationOutput = automaticReturnEngine.Compile("const onlyDeclaration = 1;", null)?.Content ?? string.Empty;
        string compactDeclarationOutput = System.Text.RegularExpressions.Regex.Replace(declarationOutput, @"\s+", string.Empty);
        if (automaticReturnEngine.Errors.Any() || compactDeclarationOutput.Contains("returnconst", StringComparison.Ordinal))
            throw new InvalidOperationException("An automatic return was inserted before a declaration. Output: " + declarationOutput);

        string labelledBlockOutput = automaticReturnEngine.Compile(
            "outerLoop: for (let i = 0; i < 1; i++) { break outerLoop; }", null)?.Content ?? string.Empty;
        string compactLabelledBlockOutput = System.Text.RegularExpressions.Regex.Replace(labelledBlockOutput, @"\s+", string.Empty);
        if (automaticReturnEngine.Errors.Any() ||
            compactLabelledBlockOutput.Contains("returnouterLoop:", StringComparison.Ordinal))
            throw new InvalidOperationException("A labelled control-flow statement was incorrectly returned as an expression. Output: " + labelledBlockOutput);

        string blockReturnOutput = automaticReturnEngine.Compile("if (true) { return 4; }\n5;", null)?.Content ?? string.Empty;
        string compactBlockReturnOutput = System.Text.RegularExpressions.Regex.Replace(blockReturnOutput, @"\s+", string.Empty);
        if (automaticReturnEngine.Errors.Any() ||
            System.Text.RegularExpressions.Regex.Matches(compactBlockReturnOutput, @"return").Count != 1 ||
            !compactBlockReturnOutput.Contains("return4;", StringComparison.Ordinal))
            throw new InvalidOperationException("An explicit return inside a control-flow block was not detected. Output: " + blockReturnOutput);

        Console.WriteLine("Automatic top-level return regression tests: PASS");
    }
    catch (Exception error)
    {
        failed++;
        Console.Error.WriteLine("Automatic top-level return regression tests: FAIL");
        Console.Error.WriteLine(error);
    }

    try
    {
        const string prepositionSource = @"
    use /deal/core;
    function myFunc(data, path) => data + path;
    const path = ""/test"";
    const myFile = new File by path, ""utf8"";
    myFunc by ""data"", path: ""/test"";
    myFunc on ""data"", path: ""/test"";
    myFunc to ""data"", path: ""/test"";
    myFunc from ""data"", path: ""/test"";
    myFunc into ""data"", path: ""/test"";
    myFunc that ""data"", path: ""/test"";
    myFile clear by;
    const trimmed = "" data "".trim by;
    const values = [1 on 2, 3 to 4, 5 from 6, 7 into 8, 9 that 10];
    const people = [{ Name: ""Ada"" }, { Name: ""Grace"" }];
    const selected = select Name from people;
    ";
        engine.Logs.Clear();
        var prepositionOutput = engine.Compile(prepositionSource, null)?.Content ?? string.Empty;
        var compactPrepositionOutput = System.Text.RegularExpressions.Regex.Replace(prepositionOutput, @"\s+", string.Empty);
        var invocationCount = System.Text.RegularExpressions.Regex.Matches(compactPrepositionOutput, @"DEAL\.invoke\(myFunc,").Count;
        if (engine.Errors.Any() ||
            !compactPrepositionOutput.Contains("newFile(path,\"utf8\")", StringComparison.Ordinal) ||
            invocationCount != 6 ||
            !compactPrepositionOutput.Contains("myFile.clear()", StringComparison.Ordinal) ||
            !compactPrepositionOutput.Contains("\"data\".trim()", StringComparison.Ordinal) ||
            compactPrepositionOutput.Contains(")\"||\"typeof", StringComparison.Ordinal) ||
            !compactPrepositionOutput.Contains("[1,2,3,4,5,6,7,8,9,10]", StringComparison.Ordinal) ||
            !compactPrepositionOutput.Contains("Select.select(\"Name\",people)", StringComparison.Ordinal))
            throw new InvalidOperationException("The BY/ON/TO/FROM/INTO/THAT prepositions did not compile as invocation scopes or ordinary comma separators. Output: " + prepositionOutput + " Errors: " + string.Join(" | ", engine.Errors));
        Console.WriteLine("Invocation preposition compilation regression test: PASS");
    }
    catch (Exception error)
    {
        failed++;
        Console.Error.WriteLine("BY instruction compilation regression test: FAIL");
        Console.Error.WriteLine(error);
    }
    
    try
    {
        using var functionSyntaxEngine = new Engine();
        functionSyntaxEngine.Resource.ApplicationDirectory = root;
        // Simulate a registered symbol colliding with the reserved JavaScript word.
        functionSyntaxEngine.SetKeyword(new MiMFa.Engine.Model.Node(
            new MiMFa.Engine.Model.Token(MiMFa.Engine.Model.TokenType.FunctionKeyword, "function"),
            MiMFa.Engine.Model.NodeType.CallStructure
        ));
        const string functionSyntaxSource = @"
            use /deal/make/number;
            function __functionSyntaxRegression(value = null) {
                return value;
            }
        ";
        var functionSyntaxOutput = functionSyntaxEngine.Compile(functionSyntaxSource, null)?.Content ?? string.Empty;
        var compactFunctionSyntaxOutput = System.Text.RegularExpressions.Regex.Replace(functionSyntaxOutput, @"\s+", string.Empty);
        if (functionSyntaxEngine.Errors.Any() ||
            !compactFunctionSyntaxOutput.Contains("this.__functionSyntaxRegression=function(", StringComparison.Ordinal) ||
            compactFunctionSyntaxOutput.Contains("Function.__functionSyntaxRegression", StringComparison.Ordinal) ||
            compactFunctionSyntaxOutput.Contains("Function.tryParseFloat", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "JavaScript function declarations were reinterpreted as registered keywords. Output: " +
                functionSyntaxOutput + " Errors: " + string.Join(" | ", functionSyntaxEngine.Errors));
        Console.WriteLine("Function declaration syntax regression test: PASS");
    }
    catch (Exception error)
    {
        failed++;
        Console.Error.WriteLine("Function declaration syntax regression test: FAIL");
        Console.Error.WriteLine(error);
    }

    try
    {
        using var deleteEngine = new Engine();
        const string deleteSource = @"
            function deleteSyntaxRegression(key, object) {
                delete this.current[key];
                if (this.current != null) delete this.current[key];
                delete object.property;
                delete object[key];
            }
        ";
        var deleteOutput = deleteEngine.Compile(deleteSource, null)?.Content ?? string.Empty;
        var compactDeleteOutput = System.Text.RegularExpressions.Regex.Replace(deleteOutput, @"\s+", string.Empty);
        var requiredDeleteExpressions = new[]
        {
            "deletethis.current[key]",
            "if(this.current!=null)deletethis.current[key]",
            "deleteobject.property",
            "deleteobject[key]"
        };
        var missingDeleteExpressions = requiredDeleteExpressions.Where(value =>
            !compactDeleteOutput.Contains(value, StringComparison.Ordinal)).ToArray();
        if (deleteEngine.Errors.Any() || missingDeleteExpressions.Length > 0 ||
            compactDeleteOutput.Contains("delete.", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "JavaScript delete expressions were altered by inferred member-access assembly. Missing: " +
                string.Join(" | ", missingDeleteExpressions) + " Output: " + deleteOutput +
                " Errors: " + string.Join(" | ", deleteEngine.Errors));
        Console.WriteLine("JavaScript delete operator regression test: PASS");
    }
    catch (Exception error)
    {
        failed++;
        Console.Error.WriteLine("JavaScript delete operator regression test: FAIL");
        Console.Error.WriteLine(error);
    }

    try
    {
        var selectLibraryPath = Path.Combine(root, "deal", "query", "select.djs");
        var selectLibrarySource = File.ReadAllText(selectLibraryPath);
        if (!selectLibrarySource.Contains("const readValue =", StringComparison.Ordinal) ||
            selectLibrarySource.Contains("const read =", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "The SELECT library must use the readValue helper and must not declare the registered name read.");
        Console.WriteLine("Query SELECT helper-name source regression test: PASS");
    }
    catch (Exception error)
    {
        failed++;
        Console.Error.WriteLine("Query SELECT helper-name source regression test: FAIL");
        Console.Error.WriteLine(error);
    }

    try
    {
        var deleteLibraryPath = Path.Combine(root, "deal", "query", "delete.djs");
        var updateLibraryPath = Path.Combine(root, "deal", "query", "update.djs");
        var deleteLibrarySource = File.ReadAllText(deleteLibraryPath);
        var updateLibrarySource = File.ReadAllText(updateLibraryPath);
        if (!deleteLibrarySource.Contains("function (targets, predicate)", StringComparison.Ordinal) ||
            deleteLibrarySource.Contains("function (targets, where)", StringComparison.Ordinal) ||
            !updateLibrarySource.Contains("function (target, fields, predicate", StringComparison.Ordinal) ||
            updateLibrarySource.Contains("function (target, fields, where", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "The mutation libraries must use predicate as the JavaScript parameter while preserving DEAL WHERE syntax.");
        Console.WriteLine("Query mutation helper-parameter source regression test: PASS");
    }
    catch (Exception error)
    {
        failed++;
        Console.Error.WriteLine("Query mutation helper-parameter source regression test: FAIL");
        Console.Error.WriteLine(error);
    }

    try
    {
        using var mutationEngine = new Engine();
        mutationEngine.Resource.ApplicationDirectory = root;
        const string mutationSource = @"
            use /deal/core;
            use /deal/query/insert;
            use /deal/query/update;
            use /deal/query/delete;
            consider targets be [{ score: 1 }, { score: 3 }];
            insert by targets, { score: 5 };
            update targets, { active: true };
            update by targets, { selected: true } where score > 2;
            delete by targets where score > 4;
        ";
        var mutationOutput = mutationEngine.Compile(mutationSource, null)?.Content ?? string.Empty;
        var compactMutationOutput = System.Text.RegularExpressions.Regex.Replace(mutationOutput, @"\s+", string.Empty);
        var requiredMutationCalls = new[]
        {
            @"Insert\.insert\(this\.targets,",
            @"Update\.update\(this\.targets,",
            @"Delete\.delete\(this\.targets,"
        };
        var missingMutationCalls = requiredMutationCalls.Where(value =>
            !System.Text.RegularExpressions.Regex.IsMatch(compactMutationOutput, value)).ToArray();
        var malformedMutationWhere = compactMutationOutput.Contains("targets.filter(", StringComparison.Ordinal)
            || compactMutationOutput.Contains("fieldswhere", StringComparison.Ordinal)
            || compactMutationOutput.Contains("targetswhere", StringComparison.Ordinal)
            || compactMutationOutput.Contains("function(target,fieldswhere", StringComparison.Ordinal)
            || compactMutationOutput.Contains("function(targets.filter", StringComparison.Ordinal);
        if (mutationEngine.Errors.Any() || missingMutationCalls.Length > 0 || malformedMutationWhere)
            throw new InvalidOperationException(
                "DEAL mutation instructions or the optional BY target separator were not assembled into their runtime calls. Missing: " +
                string.Join(" | ", missingMutationCalls) + " Output: " + mutationOutput +
                " Errors: " + string.Join(" | ", mutationEngine.Errors));

        using var mutationSampleEngine = new Engine();
        mutationSampleEngine.Resource.ApplicationDirectory = root;
        var mutationSamplePath = Path.Combine(root, "samples", "Mutation-Commands.djs");
        var mutationSampleOutput = mutationSampleEngine.Compile(File.ReadAllText(mutationSamplePath), mutationSamplePath)?.Content ?? string.Empty;
        if (string.IsNullOrWhiteSpace(mutationSampleOutput) || mutationSampleEngine.Errors.Any())
            throw new InvalidOperationException(
                "The standalone mutation sample did not compile. Output: " + mutationSampleOutput +
                " Errors: " + string.Join(" | ", mutationSampleEngine.Errors));
        Console.WriteLine("DEAL mutation instruction and sample compilation regression test: PASS");
    }
    catch (Exception error)
    {
        failed++;
        Console.Error.WriteLine("DEAL mutation instruction compilation regression test: FAIL");
        Console.Error.WriteLine(error);
    }

    try
    {
        using var visibilityEngine = new Engine();
        const string accessibilitySource = @"
            command defaultCMD_1(value = 0) => value + 1;
            public command publicCMD_1(value = 0) => value + 3;
            internal command internalCMD_1(value = 0) => value + 2;
            protected command protectedCMD_1(value = 0) => value + 2;
            private command privateCMD_1(value = 0) => value + 2;

            command async * defaultCMD_2(value = 0) => value + 1;
            public async * command publicCMD_2(value = 0) => value + 3;
            internal async * command internalCMD_2(value = 0) => value + 2;
            protected async * command protectedCMD_2(value = 0) => value + 2;
            private async * command privateCMD_2(value = 0) => value + 2;

            command async * name.space.defaultCMD_3(value = 0) => value + 1;
            public async * command name.space.publicCMD_3(value = 0) => value + 3;
            internal async * command name.space.internalCMD_3(value = 0) => value + 2;
            protected async * command name.space.protectedCMD_3(value = 0) => value + 2;
            private async * command name.space.privateCMD_3(value = 0) => value + 2;

            command defaultSettings = { mode: ""default"" };
            public command publicSettings = { mode: ""public"" };
            internal command internalSettings = { mode: ""internal"" };
            protected command protectedSettings = { mode: ""protected"" };
            private command privateSettings = { mode: ""private"" };

            command name.space.defaultSettings = { mode: ""default"" };
            public command name.space.publicSettings = { mode: ""public"" };
            internal command name.space.internalSettings = { mode: ""internal"" };
            protected command name.space.protectedSettings = { mode: ""protected"" };
            private command name.space.privateSettings = { mode: ""private"" };

            # myDefaultAction actionCount = actionCount + 1;
            public # myPublicAction actionCount = actionCount + 1;
            internal # myInternalAction actionCount = actionCount + 1;
            protected # myProtectedAction actionCount = actionCount + 1;
            private # myPrivateAction actionCount = actionCount + 1;

            function defaultFunction(value = 0) => value + 1;
            public function publicFunction(value = 0) => value + 2;
            internal function internalFunction(value = 0) => value + 3;
            protected function protectedFunction(value = 0) => value + 4;
            private function privateFunction(value = 0) => value + 5;

            function name.space.defaultFunction(value = 0) => value + 1;
            public function name.space.publicFunction(value = 0) => value + 2;
            internal function name.space.internalFunction(value = 0) => value + 3;
            protected function name.space.protectedFunction(value = 0) => value + 4;
            private function name.space.privateFunction(value = 0) => value + 5;

            Consider defaultFreeValue be 1;
            Public consider publicFreeValue be 2;
            Internal consider internalFreeValue be 3;
            Protected consider protectedFreeValue be 4;
            Private consider privateFreeValue be 5;

            Consider name.space.defaultFreeValue be 1;
            Public consider name.space.publicFreeValue be 2;
            Internal consider name.space.internalFreeValue be 3;
            Protected consider name.space.protectedFreeValue be 4;
            Private consider name.space.privateFreeValue be 5;
        ";
        var accessibilityOutput = visibilityEngine.Compile(accessibilitySource, null)?.Content ?? string.Empty;
        var requiredAccessibilityTargets = new[]
        {
            "global.defaultCMD_1 = function (",
            "globalThis.publicCMD_1 = function (",
            "global.internalCMD_1 = function (",
            "protectedCMD_1 = function (",
            "this.privateCMD_1 = function (",
            "global.defaultCMD_2 = async function* (",
            "globalThis.publicCMD_2 = async function* (",
            "global.internalCMD_2 = async function* (",
            "protectedCMD_2 = async function* (",
            "this.privateCMD_2 = async function* (",
            "global.name.space.defaultCMD_3 = async function* (",
            "globalThis.name.space.publicCMD_3 = async function* (",
            "global.name.space.internalCMD_3 = async function* (",
            "name.space.protectedCMD_3 = async function* (",
            "this.name.space.privateCMD_3 = async function* (",
            "global.defaultSettings = {",
            "globalThis.publicSettings = {",
            "global.internalSettings = {",
            "protectedSettings = {",
            "this.privateSettings = {",
            "global.name.space.defaultSettings = {",
            "globalThis.name.space.publicSettings = {",
            "global.name.space.internalSettings = {",
            "name.space.protectedSettings = {",
            "this.name.space.privateSettings = {",
            "global.myDefaultAction = (function",
            "globalThis.myPublicAction = (function",
            "global.myInternalAction = (function",
            "(myProtectedAction = (function",
            "(this.myPrivateAction = (function",
            "this.defaultFunction = function (",
            "globalThis.publicFunction = function (",
            "global.internalFunction = function (",
            "protectedFunction = function (",
            "this.privateFunction = function (",
            "this.defaultFreeValue = 1",
            "globalThis.publicFreeValue = 2",
            "global.internalFreeValue = 3",
            "protectedFreeValue = 4",
            "this.privateFreeValue = 5",
            "this.name.space.defaultFreeValue = 1",
            "globalThis.name.space.publicFreeValue = 2",
            "global.name.space.internalFreeValue = 3",
            "name.space.protectedFreeValue = 4",
            "this.name.space.privateFreeValue = 5"
        };
        var missingTargets = requiredAccessibilityTargets.Where(target =>
            !accessibilityOutput.Contains(target, StringComparison.Ordinal)).ToArray();
        if (visibilityEngine.Errors.Any() || missingTargets.Length > 0 ||
            accessibilityOutput.Contains("Public global.", StringComparison.Ordinal) ||
            accessibilityOutput.Contains("Internal global.", StringComparison.Ordinal) ||
            accessibilityOutput.Contains("Protected ", StringComparison.Ordinal) ||
            accessibilityOutput.Contains("Private ", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "Accessibility modifiers did not resolve to their expected assignment targets. Missing: " +
                string.Join(" | ", missingTargets) + " Output: " + accessibilityOutput +
                " Errors: " + string.Join(" | ", visibilityEngine.Errors)
            );
        using (var assignmentEngine = new Engine())
        {
            const string assignmentSource = @"
                public a = 66;
                private a.b = 200;
                a.b.c = 300;
                a += 10;
            ";
            var assignmentOutput = assignmentEngine.Compile(assignmentSource, null)?.Content ?? string.Empty;
            var expectedAssignments = new[]
            {
                "globalThis.a = 66",
                "this.a.b = 200",
                "a.b.c = 300",
                "a += 10"
            };
            var missingAssignments = expectedAssignments.Where(value =>
                !assignmentOutput.Contains(value, StringComparison.Ordinal)).ToArray();
            if (assignmentEngine.Errors.Any() || missingAssignments.Length > 0)
                throw new InvalidOperationException(
                    "Accessibility modifiers on nested assignment targets were not applied only to their definitions. Missing: " +
                    string.Join(" | ", missingAssignments) + " Output: " + assignmentOutput +
                    " Errors: " + string.Join(" | ", assignmentEngine.Errors));
        }
        using (var resolutionEngine = new Engine())
        {
            const string resolutionSource = @"
                internal x = ""X"";
                public a = 4;
                internal a = 40;
                protected a = 400;
                private a = 4000;
                a = 40000;
                public function b() => a;
                public function c() => global.a;
                public function d() => x;
                const aVal = a + 1;
                let bVal = b() + 1;
                var cVal = c() + 1;
                dVal = d() + 1;
            ";
            var resolutionOutput = resolutionEngine.Compile(resolutionSource, null)?.Content ?? string.Empty;
            var expectedResolution = new[]
            {
                "global.x = \"X\"",
                "globalThis.a = 4",
                "global.a = 40",
                "a = 400",
                "this.a = 4000",
                "this.a = 40000",
                "this.a + 1",
                "global.a",
                "global.x"
            };
            var missingResolution = expectedResolution.Where(value =>
                !resolutionOutput.Contains(value, StringComparison.Ordinal)).ToArray();
            if (resolutionEngine.Errors.Any() || missingResolution.Length > 0)
                throw new InvalidOperationException(
                    "Accessibility-aware name resolution did not retain all definitions or select the private-to-public precedence. Missing: " +
                    string.Join(" | ", missingResolution) + " Output: " + resolutionOutput +
                    " Errors: " + string.Join(" | ", resolutionEngine.Errors));
        }
        Console.WriteLine("DEAL declaration accessibility compilation regression test: PASS");

        using (var namespaceEngine = new Engine())
        {
            const string namespaceSource = @"
                namespace Demo.Tools {
                    command greet(value = ""world"") => ""hello "" + value;
                    greet(""DEAL"");
                    function helper() => ""private"";
                    helper();
                    public function exposed() => ""public"";
                    exposed();
                }
            ";
            var namespaceOutput = namespaceEngine.Compile(namespaceSource, null)?.Content ?? string.Empty;
            var expectedNamespaceParts = new[]
            {
                "globalThis.Demo = globalThis.Demo || {};",
                "globalThis.Demo.Tools = globalThis.Demo.Tools || {};",
                "global.Demo.Tools.greet = function (",
                "global.Demo.Tools.greet(",
                "this.Demo.Tools.helper(",
                "globalThis.Demo.Tools.exposed("
            };
            var missingNamespaceParts = expectedNamespaceParts.Where(value =>
                !namespaceOutput.Contains(value, StringComparison.Ordinal)).ToArray();
            if (namespaceEngine.Errors.Any() || missingNamespaceParts.Length > 0 ||
                namespaceEngine.Namespace.Length > 0)
                throw new InvalidOperationException(
                    "Block namespace registration, command resolution, or namespace restoration failed. Missing: " +
                    string.Join(" | ", missingNamespaceParts) + " Output: " + namespaceOutput +
                    " Errors: " + string.Join(" | ", namespaceEngine.Errors));

            const string fileNamespaceSource = @"
                namespace Demo.File;
                command identify(value = 1) => value;
                identify(2);
            ";
            var fileNamespaceOutput = namespaceEngine.Compile(fileNamespaceSource, null)?.Content ?? string.Empty;
            var expectedFileNamespaceParts = new[]
            {
                "globalThis.Demo = globalThis.Demo || {};",
                "globalThis.Demo.File = globalThis.Demo.File || {};",
                "global.Demo.File.identify = function (",
                "Demo.File.identify("
            };
            var missingFileNamespaceParts = expectedFileNamespaceParts.Where(value =>
                !fileNamespaceOutput.Contains(value, StringComparison.Ordinal)).ToArray();
            if (namespaceEngine.Errors.Any() || missingFileNamespaceParts.Length > 0 ||
                namespaceEngine.Namespace.Length > 0)
                throw new InvalidOperationException(
                    "File-scoped namespace registration or namespace restoration failed. Missing: " +
                    string.Join(" | ", missingFileNamespaceParts) + " Output: " + fileNamespaceOutput +
                    " Errors: " + string.Join(" | ", namespaceEngine.Errors));

            var explicitNamespaceOutput = namespaceEngine.Compile("Demo.File.identify(3);", null)?.Content ?? string.Empty;
            if (namespaceEngine.Errors.Any() ||
                !explicitNamespaceOutput.Contains("global.Demo.File.identify(", StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "An explicitly qualified namespace command did not resolve with its registered accessibility. Output: " +
                    explicitNamespaceOutput + " Errors: " + string.Join(" | ", namespaceEngine.Errors));
        }
        Console.WriteLine("DEAL namespace compilation regression test: PASS");
    }
    catch (Exception error)
    {
        failed++;
        Console.Error.WriteLine("DEAL declaration accessibility compilation regression test: FAIL");
        Console.Error.WriteLine(error);
    }

    try
    {
        using var syntaxEngine = new Engine();
        var commentOutput = syntaxEngine.Compile("reserve each;", null)?.Content ?? string.Empty;
        if (syntaxEngine.Errors.Any() ||
            !commentOutput.StartsWith("(async function(global) {", StringComparison.Ordinal) ||
            !commentOutput.Contains("// Reserved \"each\" as a noise" + Environment.NewLine + "}).bind({})(globalThis);", StringComparison.Ordinal))
            throw new InvalidOperationException("A top-level compilation did not retain its global wrapper, or a trailing generated line comment swallowed it. Output: " + commentOutput);

        syntaxEngine.Logs.Clear();
        const string templateSource = @"function templateFormat(value, suffix = ""!"") => value + suffix;
const prompt = `Are you sure ${templateFormat by application.engine.resource.filename(path), suffix: ""?""}`;";
        var templateOutput = syntaxEngine.Compile(templateSource, null)?.Content ?? string.Empty;
        int interpolationStart = templateOutput.IndexOf("${", StringComparison.Ordinal);
        int interpolationEnd = interpolationStart < 0 ? -1 : templateOutput.IndexOf("}", interpolationStart + 2, StringComparison.Ordinal);
        string interpolation = interpolationStart < 0 || interpolationEnd < 0
            ? string.Empty
            : templateOutput.Substring(interpolationStart + 2, interpolationEnd - interpolationStart - 2);
        if (syntaxEngine.Errors.Any() ||
            !templateOutput.StartsWith("(async function(global) {", StringComparison.Ordinal) ||
            string.IsNullOrEmpty(interpolation) ||
            interpolation.Contains("(async function(global)", StringComparison.Ordinal) ||
            interpolation.TrimEnd().EndsWith(";", StringComparison.Ordinal) ||
            !interpolation.Contains("DEAL.invoke(templateFormat", StringComparison.Ordinal))
            throw new InvalidOperationException("A template interpolation was compiled as a wrapped statement, or its containing file lost the global wrapper. Output: " + templateOutput);

        var fragment = syntaxEngine.CompileFragment("application.engine.resource.filename(path)");
        if (fragment.Contains("(async function(global)", StringComparison.Ordinal) ||
            fragment.TrimEnd().EndsWith(";", StringComparison.Ordinal))
            throw new InvalidOperationException("The explicit template expression compilation path produced a wrapped statement. Output: " + fragment);

        Console.WriteLine("Generated comments and template interpolation regression tests: PASS");
    }
    catch (Exception error)
    {
        failed++;
        Console.Error.WriteLine("Generated comments and template interpolation regression tests: FAIL");
        Console.Error.WriteLine(error);
    }

}

try
{
    string originalDirectory = Directory.GetCurrentDirectory();
    string unrelatedDirectory = Path.Combine(Path.GetTempPath(), "deal-agent-bootstrap-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(unrelatedDirectory);
    try
    {
        Directory.SetCurrentDirectory(unrelatedDirectory);
        engine.Logs.Clear();
        const string agentBootstrap = @"use /deal/web/fetch; use /deal/data/file; const control = ""\u001b"";";
        var output = engine.Compile(agentBootstrap, null)?.Content ?? string.Empty;
        if (engine.Errors.Any() || !output.Contains("\\u001b", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "The Agent module imports or JavaScript Unicode escapes failed during compilation. " +
                "Output: " + output + " Errors: " + string.Join(" | ", engine.Errors)
            );
    }
    finally
    {
        Directory.SetCurrentDirectory(originalDirectory);
        try { Directory.Delete(unrelatedDirectory, true); } catch { }
    }
    Console.WriteLine("Application-root module bootstrap regression test: PASS");
}
catch (Exception error)
{
    failed++;
    Console.Error.WriteLine("Agent module bootstrap regression test: FAIL");
    Console.Error.WriteLine(error);
}

if (addressOnly)
{
    string addressTestStatus = failed == 0 ? "PASS" : "FAIL";
    Console.WriteLine($"Resource address regression tests: {addressTestStatus}");
    return failed == 0 ? 0 : 1;
}

var runtimeDirectory = Path.Combine(root, "test", "runtimes");
var runtimeInputs = Directory.GetFiles(runtimeDirectory, "*.djs", SearchOption.TopDirectoryOnly)
    .Where(path => !Path.GetFileName(path).Equals("..djs", StringComparison.Ordinal))
    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
    .ToArray();

var runtimeFailed = 0;
foreach (var runtimePath in runtimeInputs)
{
    var runtimeName = Path.GetFileNameWithoutExtension(runtimePath);
    Console.Write($"[runtime:{runtimeName}] ");
    try
    {
        using var runtimeEngine = new Engine();
        runtimeEngine.Resource.ApplicationDirectory = root;
        var runtimeOutput = runtimeEngine.Compile(File.ReadAllText(runtimePath), runtimePath);
        if (runtimeEngine.Errors.Any() || runtimeOutput == null || string.IsNullOrWhiteSpace(runtimeOutput.Content))
            throw new InvalidOperationException("Runtime source did not compile: " + string.Join(" | ", runtimeEngine.Errors));

        Console.WriteLine("COMPILE PASS");
    }
    catch (Exception error)
    {
        runtimeFailed++;
        Console.WriteLine("COMPILE FAILED");
        Console.Error.WriteLine(error);
    }
}

if (runtimeFailed > 0)
    failed += runtimeFailed;

Console.WriteLine($"Runtime source compilation tests: {runtimeInputs.Length - runtimeFailed}/{runtimeInputs.Length} passed.");

var snapshotFailed = 0;
foreach (var inputPath in inputs)
{
    var name = Path.GetFileNameWithoutExtension(inputPath);
    var outputPath = Path.Combine(outputDirectory, name + ".js");
    var expectPath = Path.Combine(expectDirectory, name + ".js");

    Console.Write($"[{name}] ");

    try
    {
        engine.Logs.Clear();
        var output = engine.Compile(File.ReadAllText(inputPath), null);
        File.WriteAllText(outputPath, output?.Content ?? string.Empty);

        if (engine.Errors.Any() || output == null || string.IsNullOrEmpty(output.Content))
        {
            failed++;
            Console.WriteLine("COMPILATION FAILED");
            foreach (var error in engine.Errors)
                Console.Error.WriteLine(error);
            snapshotFailed++;
            continue;
        }

        if (updateExpects)
        {
            File.WriteAllText(expectPath, output.Content);
            Console.WriteLine("UPDATED EXPECTED SNAPSHOT");
            continue;
        }

        if (!File.Exists(expectPath))
        {
            failed++;
            snapshotFailed++;
            Console.WriteLine($"MISSING EXPECTED FILE: {expectPath}");
            continue;
        }

        var actual = Normalize(File.ReadAllText(outputPath));
        var expected = Normalize(File.ReadAllText(expectPath));
        if (!string.Equals(actual, expected, StringComparison.Ordinal))
        {
            failed++;
            snapshotFailed++;
            Console.WriteLine("OUTPUT MISMATCH");
            Console.Error.WriteLine($"  Actual:   {Path.GetRelativePath(root, outputPath)}");
            Console.Error.WriteLine($"  Expected: {Path.GetRelativePath(root, expectPath)}");
            continue;
        }

        Console.WriteLine("PASS");
    }
    catch (Exception error)
    {
        failed++;
        snapshotFailed++;
        Console.WriteLine("ERROR");
        Console.Error.WriteLine(error);
    }
}

try
{
    const string unicodeEscapeSource = @"const control = ""\u001b""; const symbol = ""\u{1F600}"";";
    var unicodeEscapeOutput = engine.Compile(unicodeEscapeSource, null)?.Content ?? string.Empty;
    if (engine.Errors.Any() ||
        !unicodeEscapeOutput.Contains("\\u001b", StringComparison.Ordinal) ||
        !unicodeEscapeOutput.Contains("😀", StringComparison.Ordinal))
        throw new InvalidOperationException("JavaScript hexadecimal and Unicode escapes were not decoded correctly.");
    Console.WriteLine("JavaScript Unicode string escape regression test: PASS");
}
catch (Exception error)
{
    failed++;
    Console.Error.WriteLine("JavaScript Unicode string escape regression test: FAIL");
    Console.Error.WriteLine(error);
}

try
{
    const string declarationSource = @"function createMcpSender() {
    const requestFetch = function (url) { return url; };
    return function send() { return requestFetch(""https://example.com/mcp""); };
}";
    var declarationOutput = engine.Compile(declarationSource, null)?.Content ?? string.Empty;
    if (!declarationOutput.Contains("requestFetch", StringComparison.Ordinal))
        throw new InvalidOperationException("The compiler did not preserve a local identifier declared after const.");
    Console.WriteLine("JavaScript declaration identifier regression test: PASS");
}
catch (Exception error)
{
    failed++;
    Console.Error.WriteLine("JavaScript declaration identifier regression test: FAIL");
    Console.Error.WriteLine(error);
}

try
{
    const string regexMemberSource = @"command Test = function(name) { return name; };
const validIdentifier = /^[A-Za-z_$][A-Za-z0-9_$]*$/.test(""name"");";
    var regexMemberOutput = engine.Compile(regexMemberSource, null)?.Content ?? string.Empty;
    if (engine.Errors.Any() ||
        !regexMemberOutput.Contains(".test(", StringComparison.Ordinal) ||
        regexMemberOutput.Contains(".global.Test(", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("A regex literal member call was incorrectly resolved as a DEAL command. Output: " + regexMemberOutput);
    Console.WriteLine("JavaScript regex member-access regression test: PASS");
}
catch (Exception error)
{
    failed++;
    Console.Error.WriteLine("JavaScript regex member-access regression test: FAIL");
    Console.Error.WriteLine(error);
}

try
{
    const string qualifiedFunctionSource = @"function NamespaceTest.files(paths, title = ""default"") {
    return title;
}";
    var qualifiedFunctionOutput = engine.Compile(qualifiedFunctionSource, null)?.Content ?? string.Empty;
    if (engine.Errors.Any() ||
        !qualifiedFunctionOutput.Contains("NamespaceTest.files = function", StringComparison.Ordinal) ||
        qualifiedFunctionOutput.Contains("function NamespaceTest.files", StringComparison.Ordinal))
        throw new InvalidOperationException("A namespace-qualified function declaration must compile as a valid property assignment.");
    Console.WriteLine("Namespace-qualified function declaration regression test: PASS");
}
catch (Exception error)
{
    failed++;
    Console.Error.WriteLine("Namespace-qualified function declaration regression test: FAIL");
    Console.Error.WriteLine(error);
}

try
{
    FileCryptographRegression.Run();
}
catch (Exception error)
{
    failed++;
    Console.Error.WriteLine("File encryption regression tests: FAIL");
    Console.Error.WriteLine(error);
}

Console.WriteLine();
Console.WriteLine($"Compiler snapshot tests: {inputs.Length - snapshotFailed}/{inputs.Length} passed.");
Console.WriteLine($"Compiler regression suite: {(failed == 0 ? "PASS" : "FAIL")} ({failed} failure(s)).");
return failed == 0 ? 0 : 1;

static string Normalize(string value) =>
    value.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd();


static void RunResourceAddressRegressionTests()
{
    var originalDirectory = Directory.GetCurrentDirectory();
    var sandbox = Path.Combine(Path.GetTempPath(), "deal-universal-address-tests-" + Guid.NewGuid().ToString("N"));
    var appRoot = Path.Combine(sandbox, "application");
    var processDirectory = Path.Combine(sandbox, "process");
    var sourceDirectory = Path.Combine(appRoot, "scripts", "nested");
    Directory.CreateDirectory(sourceDirectory);
    Directory.CreateDirectory(processDirectory);

    try
    {
        Directory.SetCurrentDirectory(processDirectory);
        var sourceFile = Path.Combine(sourceDirectory, "main.djs");
        File.WriteAllText(sourceFile, "// source");

        var resource = new UniversalResourceProvider
        {
            ApplicationDirectory = appRoot,
            RootAddress = "https://example.com/app/"
        };

        AssertAddress(Path.Combine(appRoot, "deal", "core"), resource.Normalize("/deal/core"), "application-root address");
        AssertAddress("https://example.com/deal/core",
            resource.Normalize("/deal/core", "https://example.com/app/main.djs"),
            "remote origin-root-relative address");
        AssertAddress("https://example.com/app/main.djs?mode=full",
            resource.Normalize("?mode=full", "https://example.com/app/main.djs"),
            "remote query-only reference");
        AssertAddress("https://example.com/app/main.djs#section",
            resource.Normalize("#section", "https://example.com/app/main.djs"),
            "remote fragment-only reference");
        bool malformedWebUriRejected = false;
        try { resource.Normalize("https://[invalid"); }
        catch (UriFormatException) { malformedWebUriRejected = true; }
        if (!malformedWebUriRejected)
            throw new InvalidOperationException("Malformed HTTP(S) addresses must be rejected explicitly.");

        bool malformedFileUriRejected = false;
        try { resource.Normalize("file://[invalid"); }
        catch (UriFormatException) { malformedFileUriRejected = true; }
        if (!malformedFileUriRejected)
            throw new InvalidOperationException("Malformed file URIs must be rejected explicitly.");
        AssertAddress("https://example.com/app/assets/a%20b%2Fc.js",
            resource.Normalize("./assets/a%20b%2Fc.js", "https://example.com/app/main.djs"),
            "remote escaped path segments remain escaped");
        AssertAddress("https://example.com/absolute/path",
            resource.Normalize("https://example.com/absolute/path"),
            "absolute HTTPS address");
        AssertAddress("http://example.org/absolute/path",
            resource.Normalize("http://example.org/absolute/path"),
            "absolute HTTP address");
        AssertAddress(Path.Combine(processDirectory, "lib", "file"), resource.Normalize("lib/file"), "plain process-relative address");
        AssertAddress(Path.Combine(sourceDirectory, "lib", "file"), resource.Normalize("./lib/file", sourceFile), "source-relative address");
        AssertAddress(Path.Combine(appRoot, "scripts", "lib", "file"), resource.Normalize("../lib/file", sourceFile), "parent-relative address");
        AssertAddress(Path.Combine(sourceDirectory, "lib", "file"), resource.Normalize("./lib/file", sourceFile), "explicit source-file base");
        AssertAddress(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "deal", "core"),
            resource.Normalize("~/deal/core"), "user-home-relative address");
        AssertAddress(Path.Combine(processDirectory, "~someone", "deal", "core"),
            resource.Normalize("~someone/deal/core"), "named tilde paths are not home-expanded");
        string drivePath = @"C:\Projects\DEAL";
        string uncPath = @"\\server\share\project";
        AssertAddress(OperatingSystem.IsWindows() ? Path.GetFullPath(drivePath) : drivePath,
            resource.Normalize(drivePath), "Windows drive path is preserved");
        AssertAddress(OperatingSystem.IsWindows() ? Path.GetFullPath(uncPath) : uncPath,
            resource.Normalize(uncPath), "Windows UNC path is preserved");
        AssertAddress(Path.Combine(sourceDirectory, "folder with spaces", "Δοκιμή.txt"),
            resource.Normalize("./folder with spaces/Δοκιμή.txt", sourceFile),
            "spaces and Unicode in local paths");
        AssertAddress(Path.Combine(sourceDirectory, "lib", "file"),
            resource.Normalize("./nested/../lib//file", sourceFile),
            "local dot segments and repeated separators");
        Directory.SetCurrentDirectory(Path.Combine(sandbox, "application"));
        AssertAddress(Path.Combine(sourceDirectory, "lib", "file"),
            resource.Normalize("./lib/file", sourceFile),
            "source-relative address is independent of later working-directory changes");
        Directory.SetCurrentDirectory(processDirectory);
        AssertAddress(Path.Combine(processDirectory, "lib", "file"), resource.Normalize("lib/file", "https://example.com/app/page.html"), "plain paths remain local with remote base");

        AssertAddress("https://example.com/app/modules/dep.djs",
            resource.Normalize("./modules/dep.djs", "https://example.com/app/main.djs"),
            "remote dot-relative address");
        AssertAddress("https://example.com/app/shared/dep.djs",
            resource.Normalize("../shared/dep.djs", "https://example.com/app/modules/main.djs"),
            "remote parent-relative address");
        AssertAddress("https://cdn.example.com/lib/file.js",
            resource.Normalize("//cdn.example.com/lib/file.js", "https://example.com/app/main.djs"),
            "protocol-relative URL");
        AssertAddress("https://example.com/lib/file",
            resource.Normalize("example.com/lib/file"),
            "host-like remote address");
        AssertAddress("https://example.com/",
            resource.Normalize("example.com", "mailto:user@example.com"),
            "opaque URI bases do not supply a host-address scheme");
        AssertAddress("https://localhost:5000/api",
            resource.Normalize("localhost:5000/api"),
            "localhost with explicit port");
        AssertAddress("https://127.0.0.1:5000/api",
            resource.Normalize("127.0.0.1:5000/api"),
            "IPv4 address with explicit port");
        AssertAddress("https://[::1]:5000/api",
            resource.Normalize("[::1]:5000/api"),
            "IPv6 address with explicit port");
        AssertAddress("data:text/html,%3Ctitle%3EDEAL%3C/title%3E",
            resource.Normalize("data:text/html,%3Ctitle%3EDEAL%3C/title%3E"),
            "data URI");
        AssertAddress("about:blank", resource.Normalize("about:blank"), "about URI");
        AssertAddress("mailto:user@example.com", resource.Normalize("mailto:user@example.com"), "mailto URI");
        AssertAddress("ftp://example.com/files/archive.zip",
            resource.Normalize("ftp://example.com/files/archive.zip"), "FTP URI");
        AssertAddress("ws://localhost:8080/socket",
            resource.Normalize("ws://localhost:8080/socket"), "WebSocket URI");
        AssertAddress("wss://example.com/socket",
            resource.Normalize("wss://example.com/socket"), "secure WebSocket URI");
        AssertAddress("blob:https://example.com/12345678-1234-1234-1234-123456789012",
            resource.Normalize("blob:https://example.com/12345678-1234-1234-1234-123456789012"),
            "blob URI");
        AssertAddress("ftp://cdn.example.com/lib/file.js",
            resource.Normalize("//cdn.example.com/lib/file.js", "ftp://example.com/app/main.djs"),
            "protocol-relative address inherits a non-HTTP URI scheme");
        AssertAddress("https://cdn.example.com/lib/file.js",
            resource.Normalize("//cdn.example.com/lib/file.js"),
            "protocol-relative host address uses the default HTTPS scheme");
        if (!resource.IsAbsolute("data:text/html,DEAL") ||
            !resource.IsAbsolute("https://example.com/") ||
            !resource.IsAbsolute("localhost:5000") ||
            resource.IsAbsolute("deal/core"))
            throw new InvalidOperationException("Universal absolute-address detection did not distinguish URIs, hosts, and relative paths.");
        AssertAddress("ftp://example.com/app/modules/dep.djs",
            resource.Normalize("./modules/dep.djs", "ftp://example.com/app/main.djs"),
            "relative address resolves against a non-HTTP URI base");

        var externalFile = Path.Combine(sandbox, "external space", "資料.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(externalFile)!);
        File.WriteAllText(externalFile, "test");
        AssertAddress(Path.GetFullPath(externalFile), resource.Normalize(new Uri(externalFile).AbsoluteUri), "explicit file URI");
        using (var browser = new Browser { Resource = resource })
        {
            var resolver = typeof(Browser).GetMethod("ResolveAddress", BindingFlags.Instance | BindingFlags.Public);
            if (resolver == null) throw new InvalidOperationException("The public browser address resolver is unavailable.");
            var localUrl = (string)resolver.Invoke(browser, new object[] { externalFile, null })!;
            AssertAddress(new Uri(Path.GetFullPath(externalFile)).AbsoluteUri, localUrl,
                "browser local paths are converted to file URIs");
            var dataUrl = (string)resolver.Invoke(browser, new object[] { "data:text/html,DEAL", null })!;
            AssertAddress("data:text/html,DEAL", dataUrl, "browser data URI remains unchanged");
        }
    }
    finally
    {
        Directory.SetCurrentDirectory(originalDirectory);
        try { Directory.Delete(sandbox, true); } catch { }
    }
}

static void RunNestedUseResolutionTests()
{
    string originalDirectory = Directory.GetCurrentDirectory();
    string sandbox = Path.Combine(Path.GetTempPath(), "deal-nested-use-tests-" + Guid.NewGuid().ToString("N"));
    string appRoot = Path.Combine(sandbox, "application");
    string processDirectory = Path.Combine(sandbox, "process");
    string scriptsDirectory = Path.Combine(appRoot, "scripts");
    string parentDirectory = Path.Combine(scriptsDirectory, "modules", "parent");
    string sharedDirectory = Path.Combine(scriptsDirectory, "modules", "shared");
    string noIndexDirectory = Path.Combine(scriptsDirectory, "modules", "no-index");
    Directory.CreateDirectory(parentDirectory);
    Directory.CreateDirectory(sharedDirectory);
    Directory.CreateDirectory(noIndexDirectory);
    Directory.CreateDirectory(processDirectory);

    string mainFile = Path.Combine(scriptsDirectory, "main.djs");
    string parentEntry = Path.Combine(parentDirectory, ".djs");
    string sharedEntry = Path.Combine(sharedDirectory, ".djs");
    string noIndexOne = Path.Combine(noIndexDirectory, "one.djs");
    string noIndexTwo = Path.Combine(noIndexDirectory, "two.djs");
    string attachmentDirectory = Path.Combine(scriptsDirectory, "modules", "attached");
    Directory.CreateDirectory(attachmentDirectory);
    string applicationModuleDirectory = Path.Combine(appRoot, "test");
    Directory.CreateDirectory(applicationModuleDirectory);
    string applicationModuleEntry = Path.Combine(applicationModuleDirectory, ".djs");
    File.WriteAllText(applicationModuleEntry, "command applicationRootModuleMarker = true;");
    string attachmentFile = Path.Combine(attachmentDirectory, "+setup.djs");
    string attachedNormalFile = Path.Combine(attachmentDirectory, "normal.djs");
    string detachedFile = Path.Combine(attachmentDirectory, "-excluded.djs");
    File.WriteAllText(attachmentFile, "command attachedResourceMarker = \"loaded\";");
    File.WriteAllText(attachedNormalFile, "const attachedNormalMarker = true;");
    File.WriteAllText(detachedFile, "const excludedResourceMarker = true;");
    File.WriteAllText(mainFile, "use ./modules/parent; use ./modules/no-index; use ./modules/attached/normal; use ./modules/attached/;");
    File.WriteAllText(parentEntry, "use ../shared; command parentResourceMarker = \"loaded\";");
    File.WriteAllText(sharedEntry, "command nestedResourceMarker = \"loaded\";");
    File.WriteAllText(noIndexOne, "const noIndexOne = true;");
    File.WriteAllText(noIndexTwo, "const noIndexTwo = true;");

    try
    {
        Directory.SetCurrentDirectory(processDirectory);
        using var nestedEngine = new Engine();
        nestedEngine.Resource.ApplicationDirectory = appRoot;

        var output = nestedEngine.Compile(File.ReadAllText(mainFile), mainFile);
        if (output == null || output.Errors.Count > 0 || nestedEngine.Errors.Any())
            throw new InvalidOperationException("Nested source-relative USE compilation failed: " +
                string.Join(" | ", (output?.Errors ?? new List<string>()).Concat(nestedEngine.Errors.Select(error => error.ToString()))));

        bool parentLoaded = nestedEngine.Dependencies.Any(path =>
            path.Replace('\\', '/').EndsWith("/modules/parent/.djs", StringComparison.OrdinalIgnoreCase));
        bool sharedLoaded = nestedEngine.Dependencies.Any(path =>
            path.Replace('\\', '/').EndsWith("/modules/shared/.djs", StringComparison.OrdinalIgnoreCase));
        var sharedModuleOutput = nestedEngine.Compile(File.ReadAllText(sharedEntry), sharedEntry)?.Content ?? string.Empty;
        var cachedParentOutput = nestedEngine.Compile("use ./modules/parent;", mainFile)?.Content ?? string.Empty;
        int sharedCodePosition = cachedParentOutput.IndexOf("global.nestedResourceMarker", StringComparison.Ordinal);
        int parentCodePosition = cachedParentOutput.IndexOf("global.parentResourceMarker", StringComparison.Ordinal);
        if (nestedEngine.Errors.Any() || sharedCodePosition < 0 || parentCodePosition <= sharedCodePosition)
            throw new InvalidOperationException("USE did not emit cached module code in dependency order. Output: " + cachedParentOutput);

        using var applicationRootEngine = new Engine();
        applicationRootEngine.Resource.ApplicationDirectory = appRoot;
        var applicationRootOutput = applicationRootEngine.Compile("use test;", mainFile)?.Content ?? string.Empty;
        if (applicationRootEngine.Errors.Any() ||
            !applicationRootOutput.Contains("global.applicationRootModuleMarker", StringComparison.Ordinal))
            throw new InvalidOperationException("A bare USE module name did not fall back to the application root. Output: " + applicationRootOutput);

        using var inputOverloadEngine = new Engine();
        inputOverloadEngine.Resource.ApplicationDirectory = appRoot;
        var inputOverloadOutput = inputOverloadEngine.Compile(new Input("use ./modules/parent;", mainFile))?.Content ?? string.Empty;
        int inputSharedPosition = inputOverloadOutput.IndexOf("global.nestedResourceMarker", StringComparison.Ordinal);
        int inputParentPosition = inputOverloadOutput.IndexOf("global.parentResourceMarker", StringComparison.Ordinal);
        if (inputOverloadEngine.Errors.Any() || inputSharedPosition < 0 || inputParentPosition <= inputSharedPosition)
            throw new InvalidOperationException("USE dependencies were not emitted when compilation was invoked with an Input object. Output: " + inputOverloadOutput);
        if (nestedEngine.Errors.Any() ||
            !sharedModuleOutput.StartsWith("(async function(global) {", StringComparison.Ordinal) ||
            !sharedModuleOutput.Contains("global.nestedResourceMarker", StringComparison.Ordinal) ||
            !sharedModuleOutput.EndsWith("})(globalThis);", StringComparison.Ordinal))
            throw new InvalidOperationException("A complete imported-module source did not retain its top-level global wrapper. Output: " + sharedModuleOutput);
        bool noIndexOneLoaded = nestedEngine.Dependencies.Any(path =>
            path.Replace('\\', '/').EndsWith("/modules/no-index/one.djs", StringComparison.OrdinalIgnoreCase));
        bool noIndexTwoLoaded = nestedEngine.Dependencies.Any(path =>
            path.Replace('\\', '/').EndsWith("/modules/no-index/two.djs", StringComparison.OrdinalIgnoreCase));
        bool attachmentLoaded = nestedEngine.Dependencies.Any(path =>
            path.Replace('\\', '/').EndsWith("/modules/attached/+setup.djs", StringComparison.OrdinalIgnoreCase));
        bool attachedNormalLoaded = nestedEngine.Dependencies.Any(path =>
            path.Replace('\\', '/').EndsWith("/modules/attached/normal.djs", StringComparison.OrdinalIgnoreCase));
        bool detachedFileLoaded = nestedEngine.Dependencies.Any(path =>
            path.Replace('\\', '/').EndsWith("/modules/attached/-excluded.djs", StringComparison.OrdinalIgnoreCase));
        if (!parentLoaded || !sharedLoaded || !noIndexOneLoaded || !noIndexTwoLoaded ||
            !attachmentLoaded || !attachedNormalLoaded || detachedFileLoaded)
            throw new InvalidOperationException("Nested imports, + attachments, or - folder exclusions did not preserve the source-file base. Dependencies: " +
                string.Join(", ", nestedEngine.Dependencies));
    }
    finally
    {
        Directory.SetCurrentDirectory(originalDirectory);
        try { Directory.Delete(sandbox, true); } catch { }
    }
}

static void AssertAddress(string expected, string actual, string scenario)
{
    if (!string.Equals(expected, actual, StringComparison.Ordinal))
        throw new InvalidOperationException($"{scenario}: expected '{expected}', received '{actual}'.");
}
