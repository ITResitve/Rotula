using Rotula.Core.Elements;
using Rotula.Core.Model;
using Rotula.Core.Validation;
using Rotula.Core.Variables;
using Rotula.Core.Zpl;
using Rotula.Core.Zpl.Import;
using static Rotula.Tests.ZplParserTestSupport;

namespace Rotula.Tests;

/// <summary>
/// The "ZPL template variables" option: a .zpl file whose text carries <c>{{name}}</c> placeholders can be opened with those placeholders kept
/// as variables, printed from the operator's answers, and saved as the same template again.
/// </summary>
public class ZplTemplateVariablesTests
{
    private static readonly string[] Expected =
    {
        "SIF_ARTIKEL", "NAZIV_ARTIKEL", "SARZA", "SARZA_DOBAVITELJ", "PREVZEM", "DATUM_PREVZEMA", "SKL", "SIF_DOBAVITELJ", "DOBAVITELJ",
    };

    private static ZplParseResult ParseTemplate(bool templateVariables = true) =>
        ZplParser.ParseFile(ImportFixture("template_variables"), new ZplParseOptions { TemplateVariables = templateVariables });

    /// <summary>The names the file itself carries, in order: the prompt variables, without the numbered printer field.</summary>
    private static string[] TemplateNames(LabelDocument doc) =>
        doc.Variables.Where(v => v.Kind == VariableKind.Prompt).Select(v => v.Name).ToArray();

    [Fact]
    public void Plain_import_keeps_the_placeholders_as_text_and_declares_only_the_numbered_field()
    {
        var doc = ParseTemplate(templateVariables: false).Document;

        // No template variables: the braces are plain text. The numbered field (^FN1) is the printer's own fill-in slot and keeps its variable.
        Assert.Equal(new[] { "Field1" }, doc.Variables.Select(v => v.Name).ToArray());
        Assert.Equal(VariableKind.Text, doc.Variables[0].Kind);
        Assert.Equal("2112211", doc.Variables[0].SampleValue);
        Assert.Contains(doc.Elements.OfType<TextElement>(), t => t.Text.Contains("{{PREVZEM}}", StringComparison.Ordinal));
    }

    [Fact]
    public void Template_import_declares_a_prompt_for_every_placeholder_and_keeps_the_braces()
    {
        var doc = ParseTemplate().Document;

        Assert.Equal(Expected, TemplateNames(doc));
        Assert.All(doc.Variables.Where(v => v.Kind == VariableKind.Prompt), v =>
        {
            Assert.NotNull(v.Prompt);
            Assert.True(v.Prompt!.RememberLast);
            Assert.Equal(v.Name.Replace('_', ' '), v.Prompt.Label);
        });
        // The numbered field keeps its own plain variable and its value: a template does not turn the printer's fill-in slot into a placeholder.
        var numbered = doc.Variables.Single(v => v.Name == "Field1");
        Assert.Equal(VariableKind.Text, numbered.Kind);
        Assert.Equal("2112211", numbered.SampleValue);
        // The label gets an id, because that is what the remembered answers are kept under.
        Assert.False(string.IsNullOrEmpty(doc.Id));

        // Placeholders stay in the element content, so the template can be written back exactly as it came in.
        Assert.Contains(doc.Elements.OfType<TextElement>(), t => t.Text == "{{PREVZEM}} / {{DATUM_PREVZEMA}}   Sklad. {{SKL}}");
        Assert.Contains(doc.Elements.OfType<BarcodeElement>(), b => b.Data == "{{SIF_ARTIKEL}}#{{SARZA}}");
        // Nothing else about the file changed: size and the fixed labels.
        Assert.Equal((850, 496), (doc.WidthDots, doc.HeightDots));
        Assert.Contains(doc.Elements.OfType<TextElement>(), t => t.Text == "Sarža");
    }

    [Fact]
    public void Declaring_twice_adds_nothing()
    {
        var doc = ParseTemplate().Document;
        int count = doc.Variables.Count;
        Assert.Equal(0, TemplateVariables.Declare(doc));
        Assert.Equal(count, doc.Variables.Count);
    }

    [Fact]
    public void Template_generation_writes_the_placeholders_instead_of_the_values()
    {
        var doc = ParseTemplate().Document;
        // Give every variable a value: a template still writes the placeholder, not the value.
        foreach (var v in doc.Variables.Where(v => v.Kind == VariableKind.Prompt)) v.SampleValue = "VALUE-" + v.Name;

        var zpl = ZplGenerator.GenerateTemplate(doc);
        Assert.False(zpl.HasErrors, string.Join("; ", zpl.Issues.Select(i => i.MessageKey)));
        Assert.Contains("^FD{{SIF_ARTIKEL}}  {{NAZIV_ARTIKEL}}^FS", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("^FD{{SIF_ARTIKEL}}#{{SARZA}}^FS", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("Sklad. {{SKL}}", zpl.Zpl, StringComparison.Ordinal);
        Assert.DoesNotContain("VALUE-", zpl.Zpl, StringComparison.Ordinal);
        // The placeholder name is written exactly as it is: no _5F hex escape, which another system could not match.
        Assert.DoesNotContain("5FARTIKEL", zpl.Zpl, StringComparison.Ordinal);
    }

    [Fact]
    public void Template_generation_keeps_fixed_text_shapes_the_label_size_and_the_numbered_field()
    {
        var doc = ParseTemplate().Document;
        var zpl = ZplGenerator.GenerateTemplate(doc);

        Assert.Contains("^PW850", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("^LL496", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("^CI28", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("^FDPrevzem^FS", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("^FDDobavitelj^FS", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("^GB836,492,2,B,0^FS", zpl.Zpl, StringComparison.Ordinal);
        // A numbered field carries the data it came with, so the printer's own fill-in slot still works.
        Assert.Contains("^FN1^FD2112211^FS", zpl.Zpl, StringComparison.Ordinal);
    }

    [Fact]
    public void Printing_fills_the_placeholders_from_the_answers()
    {
        var doc = ParseTemplate().Document;
        var context = new VariableContext
        {
            PromptAnswers = new Dictionary<string, string>
            {
                ["SIF_ARTIKEL"] = "105616", ["NAZIV_ARTIKEL"] = "Vijak M8", ["SARZA"] = "2026-01",
                ["SARZA_DOBAVITELJ"] = "B-77", ["PREVZEM"] = "P-12", ["DATUM_PREVZEMA"] = "07.12.2026",
                ["SKL"] = "S1", ["SIF_DOBAVITELJ"] = "D-9", ["DOBAVITELJ"] = "Kovinar d.o.o.",
            },
            RequirePromptAnswers = true,
        };

        var zpl = ZplGenerator.GenerateWithVariables(doc, context);

        Assert.False(zpl.HasErrors, string.Join("; ", zpl.Issues.Where(i => i.Severity == ValidationSeverity.Error).Select(i => i.MessageKey)));
        Assert.Contains("^FD105616  Vijak M8^FS", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("^FD105616#2026-01^FS", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("Sklad. S1", zpl.Zpl, StringComparison.Ordinal);
        Assert.DoesNotContain("{{", zpl.Zpl, StringComparison.Ordinal);
    }

    [Fact]
    public void Printing_without_answers_refuses_when_the_answers_are_required()
    {
        var doc = ParseTemplate().Document;
        var zpl = ZplGenerator.GenerateWithVariables(doc, new VariableContext { RequirePromptAnswers = true });

        Assert.True(zpl.HasErrors);
        Assert.Contains(zpl.Issues, i => i.MessageKey == VariableMessageKeys.PromptMissingAnswer);
    }

    [Fact]
    public void A_template_written_and_opened_again_has_the_same_variables()
    {
        var first = ParseTemplate().Document;
        var written = ZplGenerator.GenerateTemplate(first);

        var again = ZplParser.Parse(written.Zpl, new ZplParseOptions { TemplateVariables = true }).Document;

        Assert.Equal(Expected, TemplateNames(again));
        Assert.Contains(again.Elements.OfType<BarcodeElement>(), b => b.Data == "{{SIF_ARTIKEL}}#{{SARZA}}");
        // The generated file is pure ASCII: text that is not ASCII is written with ^FH hex escapes and comes back as the same text.
        Assert.All(written.Zpl, c => Assert.True(c is >= ' ' and <= '~' or '\n' or '\r', $"Unexpected character U+{(int)c:X4} in the generated file."));
        Assert.Contains(again.Elements.OfType<TextElement>(), t => t.Text == "Sarža");
    }
}
