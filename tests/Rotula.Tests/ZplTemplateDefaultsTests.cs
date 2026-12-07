using Rotula.Core.Elements;
using Rotula.Core.Model;
using Rotula.Core.Variables;
using Rotula.Core.Zpl;
using Rotula.Core.Zpl.Import;
using static Rotula.Tests.ZplParserTestSupport;

namespace Rotula.Tests;

/// <summary>
/// Default values of a template, written as <c>{{name=value}}</c> (usually in a block of <c>^FX</c> comments): they fill the variables, so the label
/// shows a complete example before anything is typed, and they are offered to the operator when printing.
/// </summary>
public class ZplTemplateDefaultsTests
{
    private static ZplParseResult Parse(bool templateVariables = true) =>
        ZplParser.ParseFile(ImportFixture("template_defaults"), new ZplParseOptions { TemplateVariables = templateVariables });

    [Fact]
    public void Default_lines_fill_the_variables_of_the_template()
    {
        var doc = Parse().Document;
        var byName = doc.Variables.ToDictionary(v => v.Name, StringComparer.OrdinalIgnoreCase);

        Assert.Equal(9, TemplateVariables.DefaultsIn(doc).Count);
        Assert.Equal("105616", byName["SIF_ARTIKEL"].SampleValue);
        Assert.Equal("Vijak M8 x 40 DIN 933", byName["NAZIV_ARTIKEL"].SampleValue);
        Assert.Equal("2026-00125", byName["SARZA"].SampleValue);
        Assert.Equal("LOT-ABC-125", byName["SARZA_DOBAVITELJ"].SampleValue);
        Assert.Equal("PR-2026-00125", byName["PREVZEM"].SampleValue);
        Assert.Equal("07.12.2026", byName["DATUM_PREVZEMA"].SampleValue);
        Assert.Equal("GLAVNI", byName["SKL"].SampleValue);
        Assert.Equal("D00125", byName["SIF_DOBAVITELJ"].SampleValue);
        Assert.Equal("ABC d.o.o.", byName["DOBAVITELJ"].SampleValue);
        // Every placeholder is a prompt; the numbered printer field keeps its own plain variable.
        Assert.Equal(
            new[] { "DATUM_PREVZEMA", "DOBAVITELJ", "NAZIV_ARTIKEL", "PREVZEM", "SARZA", "SARZA_DOBAVITELJ", "SIF_ARTIKEL", "SIF_DOBAVITELJ", "SKL" },
            doc.Variables.Where(v => v.Kind == VariableKind.Prompt).Select(v => v.Name).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(VariableKind.Text, doc.Variables.Single(v => v.Name == "Field1").Kind);
    }

    [Fact]
    public void Defaults_are_read_only_for_prompt_variables_and_only_when_the_option_is_on()
    {
        // Without the template option the {{name}} braces stay plain text and no variable is declared, so there is nothing to fill.
        var plain = Parse(templateVariables: false).Document;
        Assert.All(plain.Variables, v => Assert.Equal(VariableKind.Text, v.Kind));

        // A variable of another kind is not overwritten by a default line.
        var doc = Parse().Document;
        var counter = doc.Variables.First(v => v.Name == "SARZA");
        counter.Kind = VariableKind.Text;
        counter.SampleValue = "kept";
        TemplateVariables.ApplyDefaults(doc);
        Assert.Equal("kept", counter.SampleValue);
        Assert.Equal("105616", doc.Variables.Single(v => v.Name == "SIF_ARTIKEL").SampleValue);
    }

    [Fact]
    public void The_label_shows_the_defaults_before_anything_is_typed()
    {
        var doc = Parse().Document;

        // What the canvas and the preview resolve with no data and no answers: the sample values, which are the defaults.
        var values = VariableEngine.BuildPreviewData(doc, new VariableContext());
        Assert.Equal("105616", values["SIF_ARTIKEL"]);
        Assert.Equal("Vijak M8 x 40 DIN 933", values["NAZIV_ARTIKEL"]);
        Assert.Equal("ABC d.o.o.", values["DOBAVITELJ"]);
    }

    [Fact]
    public void Printing_without_answers_uses_the_defaults()
    {
        var doc = Parse().Document;

        var zpl = ZplGenerator.Generate(doc);

        Assert.False(zpl.HasErrors, string.Join("; ", zpl.Issues.Where(i => i.Severity == Rotula.Core.Validation.ValidationSeverity.Error).Select(i => i.MessageKey)));
        Assert.Contains("^FD105616  Vijak M8 x 40 DIN 933^FS", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("^FD105616#2026-00125^FS", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("Sklad. GLAVNI", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("^FDD00125 ABC d.o.o.^FS", zpl.Zpl, StringComparison.Ordinal);
        // No field still carries a placeholder; the default lines above stay as comments, which the printer ignores.
        Assert.DoesNotContain("^FD{{", zpl.Zpl, StringComparison.Ordinal);
    }

    [Fact]
    public void A_saved_template_keeps_the_default_lines_and_still_writes_the_placeholders()
    {
        var doc = Parse().Document;

        var zpl = ZplGenerator.GenerateTemplate(doc);

        // The default lines are comments the printer ignores: they stay in the file as they came in.
        Assert.Contains("^FX {{SIF_ARTIKEL=105616}}^FS", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("^FX {{DOBAVITELJ=ABC d.o.o.}}^FS", zpl.Zpl, StringComparison.Ordinal);
        // The fields keep the placeholders, not the default values.
        Assert.Contains("^FD{{SIF_ARTIKEL}}  {{NAZIV_ARTIKEL}}^FS", zpl.Zpl, StringComparison.Ordinal);
        Assert.DoesNotContain("^FD105616", zpl.Zpl, StringComparison.Ordinal);
        Assert.Contains("^FN1^FD2112211^FS", zpl.Zpl, StringComparison.Ordinal);
    }

    [Fact]
    public void Defaults_survive_a_round_trip_through_a_saved_template()
    {
        var first = Parse().Document;
        var written = ZplGenerator.GenerateTemplate(first);

        var again = ZplParser.Parse(written.Zpl, new ZplParseOptions { TemplateVariables = true }).Document;

        Assert.Equal("105616", again.Variables.Single(v => v.Name == "SIF_ARTIKEL").SampleValue);
        Assert.Equal("ABC d.o.o.", again.Variables.Single(v => v.Name == "DOBAVITELJ").SampleValue);
        Assert.Equal(9, TemplateVariables.DefaultsIn(again).Count);
    }

    [Fact]
    public void Declaring_again_after_the_defaults_changed_is_work_to_do()
    {
        var doc = Parse().Document;
        Assert.False(TemplateVariables.HasPendingWork(doc));

        var variable = doc.Variables.Single(v => v.Name == "SKL");
        variable.SampleValue = "OTHER";
        Assert.True(TemplateVariables.HasPendingWork(doc));
        Assert.Equal(1, TemplateVariables.ApplyDefaults(doc));
        Assert.Equal("GLAVNI", variable.SampleValue);
        Assert.False(TemplateVariables.HasPendingWork(doc));
    }
}
