using Rotula.Core.Elements;
using Rotula.Core.Model;
using Rotula.Core.Zpl;
using Rotula.Core.Zpl.Import;
using Rotula.Core.Zpl.Catalog;
using static Rotula.Tests.ZplParserTestSupport;

namespace Rotula.Tests;

/// <summary>
/// The three ZPL context commands: ^CC changes the command prefix, ^CD the parameter delimiter and ^CT the control prefix.
/// Everything after them is read with the new character(s); a file opened and generated again comes out in the standard
/// form with the same label, and an untouched file is still saved byte for byte by the app.
/// </summary>
public class ZplContextCommandTests
{
    /// <summary>Notices such as "no ^PW in the file" are fine here; a missed command or parameter is not.</summary>
    private static void AssertNoUnexpected(ZplParseResult r) =>
        Assert.DoesNotContain(r.Warnings, w => w.MessageKey is "Import.Command.Unknown" or "Import.Text.Stray" or "Import.Parameter.Invalid" or "Import.Parameter.OutOfRange" or "Import.Setting.Unsupported" or "Import.Internal.Error");

    /// <summary>parse → generate → parse must give the same document, with standard prefixes in the generated ZPL.</summary>
    private static (LabelDocument First, string Zpl) RoundTrip(string zpl)
    {
        var first = ZplParser.Parse(zpl);
        var generated = ZplGenerator.Generate(first.Document);
        Assert.False(generated.HasErrors, string.Join(", ", generated.Issues.Select(i => i.MessageKey)));
        ZplParserTestSupport.AssertSame(first.Document, ZplParser.Parse(generated.Zpl).Document);
        return (first.Document, generated.Zpl);
    }

    [Fact]
    public void A_changed_command_prefix_is_read_and_written_back_in_the_standard_form()
    {
        const string input = "^XA^CC**PW800*LL400*FO10,20*A0N,30,30*FDHello*FS*XZ";
        var r = ZplParser.Parse(input);
        AssertNoUnexpected(r);
        var text = Assert.IsType<TextElement>(Assert.Single(r.Document.Elements));
        Assert.Equal("Hello", text.Text);
        Assert.Equal(10, text.X);
        Assert.Equal(20, text.Y);
        Assert.Equal(800, r.Document.WidthDots);
        Assert.Equal(400, r.Document.HeightDots);

        var generated = ZplGenerator.Generate(r.Document);
        Assert.False(generated.HasErrors);
        Assert.DoesNotContain('*', generated.Zpl);
        Assert.Contains("^FDHello^FS", generated.Zpl, StringComparison.Ordinal);
        Assert.Contains("^FO10,20", generated.Zpl, StringComparison.Ordinal);
        Assert.DoesNotContain("^CC", generated.Zpl, StringComparison.Ordinal);
        ZplParserTestSupport.AssertSame(r.Document, ZplParser.Parse(generated.Zpl).Document);
        Assert.Equal(generated.Zpl, ZplGenerator.Generate(ZplParser.Parse(generated.Zpl).Document).Zpl);
    }

    [Fact]
    public void A_changed_delimiter_splits_parameters_but_never_field_data()
    {
        const string input = "^XA^CD;^PW800^FO10;20^A0N;30;30^FDHello;World^FS^XZ";
        var r = ZplParser.Parse(input);
        AssertNoUnexpected(r);
        var text = Assert.IsType<TextElement>(Assert.Single(r.Document.Elements));
        Assert.Equal("Hello;World", text.Text);
        Assert.Equal(10, text.X);
        Assert.Equal(20, text.Y);
        Assert.Equal(30, text.FontHeight);

        // The generated ZPL is in the standard form, with commas between parameters and the delimiter inside data untouched.
        string generated = ZplGenerator.Generate(r.Document).Zpl;
        Assert.Contains("^FO10,20^A0N,30,30^FDHello;World^FS", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void A_changed_control_prefix_is_followed_and_kept_raw_commands_are_rewritten()
    {
        var r = ZplParser.Parse("^XA^CT!!ZOO123^XZ");
        // The unknown tilde command is kept (with a notice), now written with the standard tilde prefix.
        Assert.Contains(r.Warnings, w => w.MessageKey == "Import.Command.Unknown");
        var raw = Assert.IsType<RawZplElement>(Assert.Single(r.Document.Elements));
        Assert.Equal("~ZOO123", raw.Zpl);
        string zpl = ZplGenerator.Generate(r.Document).Zpl;
        Assert.Contains("~ZOO123", zpl, StringComparison.Ordinal);
        ZplParserTestSupport.AssertSame(r.Document, ZplParser.Parse(zpl).Document);
    }

    [Fact]
    public void A_download_with_a_changed_control_prefix_is_still_a_download()
    {
        const string input = "^XA^CT!!DGR:LOGO.GRF,8,1,FF^XZ";
        var r = ZplParser.Parse(input);
        Assert.Contains(r.Document.StoredGraphics, g => g.Path == "R:LOGO.GRF");
        string zpl = ZplGenerator.Generate(r.Document).Zpl;
        Assert.Contains("~DGR:LOGO.GRF", zpl, StringComparison.Ordinal);
    }

    [Fact]
    public void A_context_change_that_would_make_the_characters_ambiguous_is_kept_raw()
    {
        // A command prefix that equals the delimiter cannot be told apart from a parameter; the command is kept untouched.
        var r = ZplParser.Parse("^XA^CC,^FO10,10^FDx^FS^XZ");
        Assert.Contains(r.Warnings, w => w.MessageKey == "Import.Command.Unknown");
        var raw = Assert.IsType<RawZplElement>(r.Document.Elements[0]);
        Assert.Equal("^CC,", raw.Zpl);
        string zpl = ZplGenerator.Generate(r.Document).Zpl;
        Assert.Contains("^CC,", zpl, StringComparison.Ordinal);
        // The text field after it was read with the standard characters as before.
        Assert.Contains(r.Document.Elements, e => e is TextElement { Text: "x" });
    }

    [Fact]
    public void The_three_context_commands_are_now_supported_and_their_examples_round_trip()
    {
        foreach (string id in new[] { "^CC", "^CD", "^CT" })
        {
            var c = ZplCommandCatalog.Find(id)!;
            Assert.Equal(ZplCommandStatus.Supported, c.Status);
            Assert.True(c.Parser);
            Assert.False(c.Generator);
            var r = ZplParser.Parse("^XA" + c.Example + "^XZ");
            AssertNoUnexpected(r);
            RoundTrip("^XA" + c.Example + "^XZ");
        }
    }

    [Fact]
    public void The_prefix_change_can_be_undone_and_the_same_file_can_use_both_prefixes()
    {
        // The example of ^CC changes the prefix and changes it back, so the standard ^XZ still closes the label.
        var r = ZplParser.Parse("^XA^CC!!FO10,10!A0N,30,30!FDx!FS!CC^^XZ");
        AssertNoUnexpected(r);
        var text = Assert.IsType<TextElement>(Assert.Single(r.Document.Elements));
        Assert.Equal("x", text.Text);
        _ = RoundTrip("^XA^CC!!FO10,10!A0N,30,30!FDx!FS!CC^^XZ");
    }
}
