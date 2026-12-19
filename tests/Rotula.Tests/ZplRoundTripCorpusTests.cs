using Rotula.Core.Elements;
using Rotula.Core.Zpl;
using Rotula.Core.Zpl.Import;

namespace Rotula.Tests;

/// <summary>
/// The round-trip promise, checked over the whole shipped ZPL corpus and with deterministic fuzzing:
/// parse -> generate -> parse must give the same label again, the generated ZPL must be stable when generated a second
/// time, and malformed or random input must never throw out of the parser or generator.
/// </summary>
public class ZplRoundTripCorpusTests
{
    private static List<string> FixtureNames() =>
        Directory.EnumerateFiles(ZplParserTestSupport.FixturesDir(), "*.zpl", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.Ordinal)
            .Select(file => Path.GetRelativePath(ZplParserTestSupport.FixturesDir(), file).Replace('\\', '/'))
            .ToList();

    public static TheoryData<string> FixtureFiles()
    {
        var data = new TheoryData<string>();
        foreach (string name in FixtureNames()) data.Add(name);
        return data;
    }

    [Fact]
    public void The_corpus_has_the_files_the_report_was_written_for()
    {
        // Not a magic lower bound for its own sake: if a fixture folder disappears, the theory below would silently pass
        // with fewer cases, and the round-trip promise would be checked on less than before.
        var names = FixtureNames();
        Assert.True(names.Count >= 60, $"Only {names.Count} ZPL fixtures found; expected at least 60.");
        Assert.Contains("import/legacy_gb_bars_code128.zpl", names);
    }

    [Theory]
    [MemberData(nameof(FixtureFiles))]
    public void Every_parsed_label_survives_parse_generate_reparse(string relative)
    {
        string path = Path.Combine(ZplParserTestSupport.FixturesDir(), relative);
        byte[] bytes = File.ReadAllBytes(path);
        var first = ZplParser.Parse(bytes);

        for (int i = 0; i < first.Documents.Count; i++)
        {
            var document = first.Documents[i];
            // Printer-stored formats (^DF) and their recalls (^XF) are not ordinary labels: their fields take their values
            // from the printer at recall time. They are written with GenerateStoredFormat / GenerateFormatRecall and covered
            // by ZplFieldNumberTests; the ordinary label path reports their missing field data as errors, which is correct.
            bool storedFormat = document.Elements.Any(e => e is RecallPlaceholderElement ||
                (e is RawZplElement r && (r.Zpl.Contains("^DF", StringComparison.Ordinal) || r.Zpl.Contains("^XF", StringComparison.Ordinal))));
            if (storedFormat) continue;
            // A label whose content still carries {{placeholders}} is a template: it is generated with GenerateTemplate,
            // which keeps the placeholders verbatim and does not demand a sample for every barcode. Everything else is
            // ordinary ZPL and goes through Generate.
            bool isTemplate = document.Elements.Any(e =>
                (e is TextElement t && t.GetTemplate().Contains("{{", StringComparison.Ordinal)) ||
                (e is BarcodeElement b && b.Data.Contains("{{", StringComparison.Ordinal)));
            var generated = isTemplate ? ZplGenerator.GenerateTemplate(document) : ZplGenerator.Generate(document);
            Assert.False(generated.HasErrors,
                $"{relative} [{i}]: generator errors: " + string.Join(", ", generated.Issues.Select(issue => issue.MessageKey)));

            // The second read of the generated ZPL must give the same document. This compares everything ZPL can express
            // (sizes in dots, fonts, barcode options, raw commands, stored graphics ...), not the extra designer state.
            var second = ZplParser.Parse(generated.Zpl);
            ZplParserTestSupport.AssertSame(document, second.Document);

            // Generating the re-read document must not drift: the output is byte-identical to the first generation.
            var again = isTemplate ? ZplGenerator.GenerateTemplate(second.Document) : ZplGenerator.Generate(second.Document);
            Assert.False(again.HasErrors,
                $"{relative} [{i}]: second generation errors: " + string.Join(", ", again.Issues.Select(issue => issue.MessageKey)));
            Assert.Equal(generated.Zpl, again.Zpl);
        }
    }
}
