using Rotula.Core.Elements;
using Rotula.Core.Model;
using Rotula.Core.Text;
using Rotula.Core.Zpl;
using Rotula.Rendering;
using Rotula.Rendering.Input;

namespace Rotula.Tests;

/// <summary>The simple rich-text markup (<c>&lt;b&gt;</c>, <c>&lt;i&gt;</c>, <c>&lt;u&gt;</c>) in Windows-font texts.</summary>
public class RichTextLayoutTests
{
    private static TextRasterRequest Request(string text) => new(text, FontChoice.ForWindows("Arial", 14), 203);

    [Fact]
    public void Parse_splits_text_into_styled_runs_and_keeps_unknown_markup_literal()
    {
        var runs = RichTextMarkup.Parse("a<b>bo</b>ld <i>it</i> <u>u</u> <x>");
        Assert.Equal("a", runs[0].Text);
        Assert.False(runs[0].Bold);
        Assert.Equal("bo", runs[1].Text);
        Assert.True(runs[1].Bold);
        Assert.Equal("ld ", runs[2].Text);
        Assert.False(runs[2].Bold);
        Assert.True(runs.Any(r => r.Italic && r.Text == "it"));
        Assert.True(runs.Any(r => r.Underline && r.Text == "u"));
        Assert.Contains("<x>", string.Concat(runs.Select(r => r.Text)));
    }

    [Fact]
    public void Contains_knows_all_supported_tags_and_returns_false_for_plain_text()
    {
        Assert.True(RichTextMarkup.Contains("<b>x</b>"));
        Assert.True(RichTextMarkup.Contains("<I>x</I>"));
        Assert.True(RichTextMarkup.Contains("<u>x</u>"));
        Assert.False(RichTextMarkup.Contains("plain text <x>"));
        Assert.False(RichTextMarkup.Contains(null));
    }

    [Fact]
    public void Tags_are_not_drawn_as_characters_and_bold_text_has_more_ink_than_regular()
    {
        static int Dark(string text)
        {
            using var result = LabelRenderer.RenderBitmap(new RenderLabel(900, 160, 300,
                new RenderElement[] { new RenderText { Text = text, FontHeightDots = 60, FamilyName = "Arial", X = 10, Y = 10 } }));
            int dark = 0;
            for (int y = 0; y < result.Bitmap.Height; y++)
                for (int x = 0; x < result.Bitmap.Width; x++)
                    if (result.Bitmap.GetPixel(x, y).Red < 128) dark++;
            return dark;
        }
        int regular = Dark("HHHHHHHH");
        int bold = Dark("<b>HHHHHHHH</b>");
        Assert.True(bold > regular, $"bold {bold} should have more ink than regular {regular}");
        Assert.True(bold < regular * 5, "the tags must not be drawn as visible characters");
    }

    [Fact]
    public void Rich_text_measures_like_its_visible_text_and_supports_box_wrapping()
    {
        var rasterizer = new SkiaTextRasterizer();
        var plain = rasterizer.Measure(new TextRasterRequest("alpha beta gamma delta epsilon", FontChoice.ForWindows("Arial", 14), 203, BoxWidthDots: 250, MaxLines: 10));
        var rich = rasterizer.Measure(new TextRasterRequest("alpha <b>beta</b> <i>gamma</i> delta epsilon", FontChoice.ForWindows("Arial", 14), 203, BoxWidthDots: 250, MaxLines: 10));
        Assert.True(plain.LineCount >= 2);
        Assert.True(rich.LineCount >= 2);
        Assert.InRange(rich.WidthDots, 249, 251);
        Assert.True(rich.HeightDots > 0);
        Assert.Equal(TextOverflow.None, rich.Overflow);
    }

    [Fact]
    public void Rasterising_a_rich_text_gives_a_bitmap_with_the_measured_size()
    {
        var rasterizer = new SkiaTextRasterizer();
        var request = Request("<b>bold</b> and <u>underlined</u>");
        var measured = rasterizer.Measure(request);
        var result = rasterizer.Rasterize(request);
        Assert.Equal(measured.WidthDots, result.Measurement.WidthDots);
        Assert.Equal(measured.HeightDots, result.Measurement.HeightDots);
        Assert.True(result.Bitmap.Width > 0 && result.Bitmap.Height > 0);
        Assert.True(result.Bitmap.PackedRows.Any(b => b != 0));
    }

    [Fact]
    public void ATagMarked_windows_font_text_generates_a_printable_graphic_without_errors()
    {
        var doc = CoreTestSupport.NewDoc(new TextElement
        {
            X = 10, Y = 10, Text = "<b>milk</b> and <i>egg</i>", Font = FontChoice.ForWindows("Arial", 12),
        });
        var result = ZplGenerator.Generate(doc, null, new SkiaTextRasterizer());
        Assert.False(result.HasErrors, string.Join("; ", result.Issues));
        Assert.Contains("^GF", result.Zpl);
    }

}
