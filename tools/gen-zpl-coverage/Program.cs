using System.Text;
using Rotula.Core.Zpl.Catalog;

// Rewrites docs/zpl-coverage.md and docs/zpl-conformance.md from the command catalogue
// (src/Rotula.Core/Zpl/Catalog/commands.json) and the real parser/generator.
// It needs no arguments: it finds the repository by looking for Rotula.sln, starting at the current folder and then at the program.
string? root = FindRoot(Directory.GetCurrentDirectory()) ?? FindRoot(AppContext.BaseDirectory);
if (root is null)
{
    Console.WriteLine("Could not find the Rotula repository (a folder with Rotula.sln). Run this tool from inside the repository.");
    return 1;
}

int changed = 0;
changed += WriteIfChanged(Path.Combine(root, "docs", "zpl-coverage.md"), ZplCoverageReport.Render());
changed += WriteIfChanged(Path.Combine(root, "docs", "zpl-conformance.md"), ZplConformanceReport.Render());
int failures = ZplConformanceReport.FailureCount();
Console.WriteLine($"Probed {ZplCommandCatalog.All.Count} commands: {failures} failed.");
if (failures > 0) Console.WriteLine("Some probes failed: fix them before committing the conformance page.");
return 0;

int WriteIfChanged(string target, string text)
{
    string? current = File.Exists(target) ? File.ReadAllText(target, Encoding.UTF8).Replace("\r\n", "\n", StringComparison.Ordinal) : null;
    if (current == text)
    {
        Console.WriteLine(Path.GetFileName(target) + " is already up to date.");
        return 0;
    }

    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    // LF endings and no byte order mark, so the file is identical on every machine and the staleness test compares like with like.
    File.WriteAllText(target, text, new UTF8Encoding(false));
    Console.WriteLine("Wrote " + target + ".");
    return 1;
}

static string? FindRoot(string start)
{
    var dir = new DirectoryInfo(start);
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Rotula.sln"))) dir = dir.Parent;
    return dir?.FullName;
}
