using Rotula.Rendering;
using Rotula.Rendering.Input;
using SkiaSharp;
using static Rotula.Tests.RenderingTestSupport;

namespace Rotula.Tests;

/// <summary>
/// Regression tests for the text metrics of the preview: the two stand-in typefaces (the printer's own fonts are not
/// redistributable) must scale linearly with the requested height and keep their character widths (monospace is
/// monospace, sans is proportional, bold is wider). Real Zebra font metrics still have to be compared with a print.
/// </summary>
public class RenderingFontMetricTests
{
    private static SKRectI Ink(string text, double height, RenderFontFamily family = RenderFontFamily.Sans, bool bold = false, double lineSpacing = 0)
    {
        using var rendered = LabelRenderer.RenderBitmap(new RenderLabel(900, 500, 203,
        [
            new RenderText
            {
                Text = text, FontHeightDots = height, Font = family, Bold = bold, LineSpacingDots = lineSpacing,
                X = 20, Y = 20,
            },
        ]));
        return DarkBounds(rendered.Bitmap) ?? throw new Xunit.Sdk.XunitException("No ink was drawn for: " + text);
    }

    [Fact]
    public void Ink_width_and_height_scale_linearly_with_the_font_height()
    {
        var small = Ink("HHHH", 40);
        var large = Ink("HHHH", 80);
        Assert.InRange(large.Width, small.Width * 2 - 3, small.Width * 2 + 3);
        Assert.InRange(large.Height, small.Height * 2 - 3, small.Height * 2 + 3);
    }

    [Fact]
    public void The_height_of_a_cap_letter_is_a_reasonable_part_of_the_requested_height()
    {
        var ink = Ink("HHHH", 60);
        Assert.InRange(ink.Height, 30, 65);
        Assert.InRange(ink.Width, 80, 500);
    }

    [Fact]
    public void The_monospace_stand_in_has_equal_advance_for_narrow_and_wide_characters()
    {
        var i = Ink("iiii", 60, RenderFontFamily.Mono);
        var m = Ink("MMMM", 60, RenderFontFamily.Mono);
        Assert.InRange(Math.Abs(i.Width - m.Width), 0, 2);
    }

    [Fact]
    public void The_sans_stand_in_is_proportional()
    {
        var i = Ink("iiii", 60);
        var m = Ink("MMMM", 60);
        Assert.True(i.Width + 10 < m.Width, $"iiii={i.Width} should be clearly narrower than MMMM={m.Width}");
    }

    [Fact]
    public void Bold_is_wider_than_regular_for_the_same_text_and_height()
    {
        var regular = Ink("HHHH", 60);
        var bold = Ink("HHHH", 60, bold: true);
        Assert.True(bold.Width > regular.Width, $"bold={bold.Width} should be wider than regular={regular.Width}");
    }

    [Fact]
    public void Extra_line_spacing_grows_the_block_by_that_many_dots()
    {
        var tight = Ink("H\nH", 60);
        var loose = Ink("H\nH", 60, lineSpacing: 12);
        Assert.InRange(loose.Height - tight.Height, 10, 14);
    }

    [Fact]
    public void The_same_text_rendered_at_the_same_dot_height_is_the_same_at_every_printer_dpi()
    {
        // FontHeightDots is in printer dots, so the printer resolution must not change the ink: the label is always drawn in dots.
        static SKRectI AtDpi(int dpi) => DarkBounds(RenderAt(dpi))!.Value;
        static SKBitmap RenderAt(int dpi)
        {
            var result = LabelRenderer.RenderBitmap(new RenderLabel(700, 200, dpi,
                [new RenderText { Text = "Rotula 123", FontHeightDots = 60, X = 20, Y = 20 }]));
            return result.Bitmap;
        }
        using var a = RenderAt(203);
        using var b = RenderAt(300);
        using var c = RenderAt(600);
        Assert.Equal(DarkBounds(a)!.Value, DarkBounds(b)!.Value);
        Assert.Equal(DarkBounds(a)!.Value, DarkBounds(c)!.Value);
    }
}
