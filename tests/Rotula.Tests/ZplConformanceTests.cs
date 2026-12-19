using Rotula.Core.Zpl.Catalog;

namespace Rotula.Tests;

/// <summary>
/// Keeps docs/zpl-conformance.md honest. The page is the recorded outcome of probing every catalogue command through the
/// real parser and generator; these tests fail when a probe stops passing or the committed page is stale.
/// </summary>
public class ZplConformanceTests
{
    private static string RepoRoot() => Path.GetFullPath(Path.Combine(ZplParserTestSupport.FixturesDir(), "..", ".."));

    [Fact]
    public void Every_catalogue_command_has_a_passing_probe()
    {
        var rows = ZplConformanceReport.ProbeAll();
        Assert.Equal(ZplCommandCatalog.All.Count, rows.Count);
        Assert.Equal(ZplCommandCatalog.All.Select(c => c.Id), rows.Select(r => r.Id));
        var failed = rows.Where(r => !r.Passed).ToList();
        Assert.True(failed.Count == 0, "ZPL conformance probes failed:\n" + string.Join("\n", failed.Select(r => r.Id + ": " + r.Outcome)));
        Assert.Equal(0, ZplConformanceReport.FailureCount());
        // A probe cannot pass by doing nothing: every row carries the probe that was run and an outcome sentence.
        Assert.All(rows, r => Assert.False(string.IsNullOrWhiteSpace(r.Probe)));
        foreach (var r in rows)
        {
            if (r.Status == ZplCommandStatus.Supported) Assert.StartsWith("Interpreted", r.Outcome);
            else Assert.StartsWith("Kept verbatim", r.Outcome);
        }
    }

    [Fact]
    public void The_committed_conformance_report_is_up_to_date()
    {
        string path = Path.Combine(RepoRoot(), ZplConformanceReport.RelativePath);
        Assert.True(File.Exists(path), "docs/zpl-conformance.md is missing. Run: dotnet run --project tools/gen-zpl-coverage");
        string committed = File.ReadAllText(path).Replace("\r\n", "\n");
        Assert.True(committed == ZplConformanceReport.Render(),
            "docs/zpl-conformance.md is out of date with the catalogue or the parser/generator. Run: dotnet run --project tools/gen-zpl-coverage");
    }

    [Fact]
    public void The_report_lists_every_command_and_the_summary_totals_them()
    {
        string page = ZplConformanceReport.Render();
        Assert.StartsWith("# ZPL conformance report", page);
        Assert.DoesNotContain('\r', page);
        Assert.Contains($"**{ZplCommandCatalog.All.Count} commands probed, 0 failed.**", page);
        Assert.Contains($"| **All** | **{ZplCommandCatalog.All.Count}** | **{ZplCommandCatalog.All.Count}** | **0** |", page);
        foreach (var c in ZplCommandCatalog.All) Assert.Contains("`" + c.Id + "`", page);
        Assert.Contains("## What this does not prove", page);
    }

    [Fact]
    public void The_planned_commands_are_still_accounted_for()
    {
        // The five commands that are recorded as Planned are probed like the rest: they must survive verbatim today.
        var planned = ZplConformanceReport.ProbeAll().Where(r => r.Status == ZplCommandStatus.Planned).ToList();
        Assert.Equal(new[] { "^CC", "^CD", "^CT", "^DF", "^XF" }, planned.Select(r => r.Id).OrderBy(id => id, StringComparer.Ordinal));
        Assert.All(planned, r => Assert.True(r.Passed));
    }
}
