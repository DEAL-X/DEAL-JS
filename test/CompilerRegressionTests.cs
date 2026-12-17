using MiMFa.Engine.DEAL.JS;

var root = Path.GetFullPath(args.Length > 0 ? args[0] : Directory.GetCurrentDirectory());
var inputDirectory = Path.Combine(root, "test", "inputs");
var outputDirectory = Path.Combine(root, "test", "outputs");
var expectDirectory = Path.Combine(root, "test", "expects");

Directory.CreateDirectory(outputDirectory);

var inputs = Directory.GetFiles(inputDirectory, "*.djs", SearchOption.TopDirectoryOnly)
    .Where(path => !Path.GetFileName(path).Equals("..djs", StringComparison.Ordinal))
    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (inputs.Length == 0)
{
    Console.Error.WriteLine($"No .djs test inputs found in {inputDirectory}");
    return 1;
}

using var engine = new Engine();
engine.Resource.CurrentDirectory = root;

var failed = 0;
foreach (var inputPath in inputs)
{
    var name = Path.GetFileNameWithoutExtension(inputPath);
    var outputPath = Path.Combine(outputDirectory, name + ".js");
    var expectPath = Path.Combine(expectDirectory, name + ".js");

    Console.Write($"[{name}] ");

    try
    {
        engine.Logs.Clear();
        engine.Resource.CurrentDirectory = root;
        var output = engine.Compile(File.ReadAllText(inputPath), null);
        File.WriteAllText(outputPath, output?.Content ?? string.Empty);

        if (engine.Errors.Any() || output == null || string.IsNullOrEmpty(output.Content))
        {
            failed++;
            Console.WriteLine("COMPILATION FAILED");
            foreach (var error in engine.Errors)
                Console.Error.WriteLine(error);
            continue;
        }

        if (!File.Exists(expectPath))
        {
            failed++;
            Console.WriteLine($"MISSING EXPECTED FILE: {expectPath}");
            continue;
        }

        var actual = Normalize(File.ReadAllText(outputPath));
        var expected = Normalize(File.ReadAllText(expectPath));
        if (!string.Equals(actual, expected, StringComparison.Ordinal))
        {
            failed++;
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
        Console.WriteLine("ERROR");
        Console.Error.WriteLine(error);
    }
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
    FileCryptographyRegression.Run();
}
catch (Exception error)
{
    failed++;
    Console.Error.WriteLine("File encryption regression tests: FAIL");
    Console.Error.WriteLine(error);
}

Console.WriteLine();
Console.WriteLine($"Compiler regression tests: {inputs.Length - failed}/{inputs.Length} passed.");
return failed == 0 ? 0 : 1;

static string Normalize(string value) =>
    value.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd();
