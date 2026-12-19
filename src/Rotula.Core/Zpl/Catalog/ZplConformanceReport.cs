using System.Globalization;
using System.Text;
using Rotula.Core.Elements;
using Rotula.Core.Zpl.Import;

namespace Rotula.Core.Zpl.Catalog;

/// <summary>
/// The automated evidence behind <c>docs/zpl-coverage.md</c>: one probe per catalogue command through the real parser and
/// generator. The page <c>docs/zpl-conformance.md</c> is generated from this class by <c>tools/gen-zpl-coverage</c> and a
/// test fails when the committed page differs. Unlike the coverage page it records what actually happened when a probe ran.
/// </summary>
public static class ZplConformanceReport
{
    /// <summary>Where the generated page lives, relative to the repository root.</summary>
    public const string RelativePath = "docs/zpl-conformance.md";

    /// <summary>The probe and its outcome for one catalogue command.</summary>
    public sealed record Row(string Id, string Name, string Group, ZplCommandStatus Status, string Probe, bool Passed, string Outcome);

    private static string ProbeText(ZplCommandInfo c) => c.Example.Length > 0 ? c.Example : c.Id[0] + c.Code;

    private static bool IsKept(ZplParseResult r) =>
        r.Document.Elements.Any(e => e is RawZplElement or RecallPlaceholderElement);

    /// <summary>Runs the probe for every command in the catalogue.</summary>
    public static IReadOnlyList<Row> ProbeAll() => ZplCommandCatalog.All.Select(Probe).ToList();

    /// <summary>Runs the one probe that matches the command's catalogue status and reports what happened.</summary>
    public static Row Probe(ZplCommandInfo c)
    {
        ArgumentNullException.ThrowIfNull(c);
        string probe = ProbeText(c);
        string wrapped = "^XA" + probe + "^XZ";

        ZplParseResult first;
        try { first = ZplParser.Parse(wrapped); }
        catch (Exception ex) { return Fail(c, probe, "parser threw " + ex.GetType().Name + ": " + ex.Message); }

        string? failure = null;
        string outcome;
        if (c.Status == ZplCommandStatus.Supported)
        {
            if (IsKept(first)) failure = "was kept as raw ZPL instead of being interpreted";
            else if (first.Warnings.Any(w => w.MessageKey is "Import.Command.Unknown" or "Import.Setting.Unsupported" or "Import.Internal.Error"))
                failure = "produced an unknown/setting/internal warning";
            else if (first.Warnings.Any(w => w.MessageKey is "Import.Parameter.Invalid" or "Import.Parameter.OutOfRange"))
                failure = "produced a parameter warning";

            if (failure is null)
            {
                ZplGenerationResult generated;
                try { generated = ZplGenerator.Generate(first.Document); }
                catch (Exception ex) { return Fail(c, probe, "generator threw " + ex.GetType().Name + ": " + ex.Message); }
                if (generated.HasErrors) failure = "generator reported errors: " + string.Join(", ", generated.Issues.Select(i => i.MessageKey));
                else
                {
                    string token = c.Id[0] + c.Code;
                    bool written = generated.Zpl.Contains(token, StringComparison.Ordinal);
                    if (written != c.Generator)
                        failure = c.Generator ? "catalogue says it is generated but the generated ZPL has no " + token
                                              : "catalogue says it is not generated but the generated ZPL has " + token;
                    else
                    {
                        ZplParseResult second;
                        try { second = ZplParser.Parse(generated.Zpl); }
                        catch (Exception ex) { return Fail(c, probe, "re-parsing the generated ZPL threw " + ex.GetType().Name + ": " + ex.Message); }
                        ZplGenerationResult again;
                        try { again = ZplGenerator.Generate(second.Document); }
                        catch (Exception ex) { return Fail(c, probe, "generating from the re-parsed ZPL threw " + ex.GetType().Name + ": " + ex.Message); }
                        if (again.HasErrors) failure = "second generation reported errors: " + string.Join(", ", again.Issues.Select(i => i.MessageKey));
                        else if (again.Zpl != generated.Zpl) failure = "second generation differs from the first (not stable)";
                    }
                }
            }
            outcome = failure is null ? "Interpreted, generated, stable" : "FAILED: " + failure;
        }
        else
        {
            bool kept = IsKept(first);
            string token = c.Id[0] + c.Code;
            if (!kept) failure = "was interpreted although the catalogue says it is not supported";
            ZplGenerationResult generated;
            try { generated = ZplGenerator.Generate(first.Document); }
            catch (Exception ex) { return Fail(c, probe, "generator threw " + ex.GetType().Name + ": " + ex.Message); }
            if (failure is null && generated.HasErrors) failure = "generator reported errors: " + string.Join(", ", generated.Issues.Select(i => i.MessageKey));
            if (failure is null && !generated.Zpl.Contains(token, StringComparison.Ordinal)) failure = "is missing from the generated ZPL";
            // ^FX comments are the one intentional silent case; anything else must be listed.
            if (failure is null && c.Id != "^FX" && first.Warnings.Count == 0) failure = "was kept without a warning";
            outcome = failure is null ? "Kept verbatim, written back" + (c.Id == "^FX" ? ", silent comment" : ", noticed") : "FAILED: " + failure;
        }

        return new Row(c.Id, c.Name, c.Group, c.Status, probe, failure is null, outcome);
    }

    private static Row Fail(ZplCommandInfo c, string probe, string why) =>
        new(c.Id, c.Name, c.Group, c.Status, probe, false, "FAILED: " + why);

    /// <summary>The number of commands whose probe failed.</summary>
    public static int FailureCount() => ProbeAll().Count(r => !r.Passed);

    /// <summary>Builds the whole page. Lines end with LF so the result is the same on every machine.</summary>
    public static string Render()
    {
        var rows = ProbeAll();
        var sb = new StringBuilder();
        void Line(string text = "") => sb.Append(text).Append('\n');

        Line("# ZPL conformance report");
        Line();
        Line("> This page is generated by `tools/gen-zpl-coverage` (with the coverage page) from `src/Rotula.Core/Zpl/Catalog/commands.json`.");
        Line("> Do not edit it by hand: a test fails when it is out of date. Every row is the outcome of running the real parser and");
        Line("> generator in this repository, not a hand-written claim.");
        Line();
        Line("The probe for a command is its catalogue example, or the command code alone when it has no example, wrapped in `^XA` ... `^XZ`.");
        Line("A **Supported** command must be interpreted (not kept as raw ZPL), must be written by the generator exactly when the catalogue");
        Line("says it is generated, and must survive a second pass: the generated ZPL is parsed and generated again and the two outputs must");
        Line("be identical. Every other command must be kept verbatim, written back unchanged, and listed as a notice (a `^FX` comment is");
        Line("the one silent case). The first-pass parser warnings and the semantic equality of the two documents are asserted for every");
        Line("command by `tests/Rotula.Tests/ZplCatalogTests.cs`; this page records the result of the same probes.");
        Line();
        Line("## Summary");
        Line();
        Line("| Status | Commands | Probes passed | Probes failed |");
        Line("|---|---:|---:|---:|");
        foreach (var status in Enum.GetValues<ZplCommandStatus>())
        {
            var inStatus = rows.Where(r => r.Status == status).ToList();
            if (inStatus.Count == 0) continue;
            Line($"| {StatusLabel(status)} | {inStatus.Count.ToString(CultureInfo.InvariantCulture)} | {inStatus.Count(r => r.Passed).ToString(CultureInfo.InvariantCulture)} | {inStatus.Count(r => !r.Passed).ToString(CultureInfo.InvariantCulture)} |");
        }
        Line($"| **All** | **{rows.Count.ToString(CultureInfo.InvariantCulture)}** | **{rows.Count(r => r.Passed).ToString(CultureInfo.InvariantCulture)}** | **{rows.Count(r => !r.Passed).ToString(CultureInfo.InvariantCulture)}** |");
        Line();
        int failures = rows.Count(r => !r.Passed);
        if (failures == 0) Line($"**{rows.Count.ToString(CultureInfo.InvariantCulture)} commands probed, 0 failed.**");
        else Line($"**{failures.ToString(CultureInfo.InvariantCulture)} of {rows.Count.ToString(CultureInfo.InvariantCulture)} probes FAILED - see the rows below.**");
        Line();

        Line("Two `Planned` commands also have a dedicated writer that is tested separately: `^DF` and `^XF` (store a format on the printer,");
        Line("recall it) are written by `ZplGenerator.GenerateStoredFormat` and `ZplGenerator.GenerateFormatRecall` with matching `^FN`");
        Line("field numbers. A file that contains them is still read as raw ZPL, so their probes below report kept verbatim.");
        Line();        Line("## What this does not prove");
        Line();
        Line("A passing probe means the command survives Rotula's own parser and generator. It does not mean a particular printer prints it:");
        Line("models and firmware differ, and some commands are kept for the printer without being previewed. Printing on real hardware");
        Line("(Zebra, Honeywell, Toshiba, TSC) and comparing the printout with the preview is a separate step.");
        Line();

        Line("## Commands by group");
        foreach (var group in ZplCommandCatalog.Groups)
        {
            var inGroup = rows.Where(r => r.Group == group).ToList();
            if (inGroup.Count == 0) continue;
            Line();
            Line($"### {group}");
            Line();
            Line("| Command | Name | Status | Probe | Result |");
            Line("|---|---|---|---|---|");
            foreach (var r in inGroup)
                Line($"| `{Escape(r.Id)}` | {Escape(r.Name)} | {StatusLabel(r.Status)} | `{Escape(r.Probe)}` | {Escape(r.Outcome)} |");
        }
        return sb.ToString();
    }

    private static string Escape(string s) => s.Replace("|", "\\|").Replace("\r", "").Replace("\n", " ");

    private static string StatusLabel(ZplCommandStatus status) => status switch
    {
        ZplCommandStatus.Supported => "Supported",
        ZplCommandStatus.Passthrough => "Passthrough",
        ZplCommandStatus.Planned => "Planned",
        ZplCommandStatus.OutOfScope => "Out of scope",
        _ => status.ToString(),
    };
}
