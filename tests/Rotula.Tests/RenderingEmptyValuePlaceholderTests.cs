using Rotula.App.Editing;
using Rotula.Core.Elements;
using Rotula.Core.Model;
using Rotula.Rendering.Input;

namespace Rotula.Tests;

/// <summary>When a variable value is empty, the design canvas shows a labelled hatched box (the template with the variable
/// names) so the object stays visible and clickable; the exports and print preview keep the truthful empty rendering.</summary>
public class RenderingEmptyValuePlaceholderTests
{
    private static LabelDocument Doc(params LabelElement[] elements) => CoreTestSupport.NewDoc(elements);

    private static LabelDocument TextDoc() => Doc(new TextElement { X = 10, Y = 10, Text = "{{PRICE}}", FontHeight = 30, FontWidth = 30 });

    [Fact]
    public void An_empty_variable_text_gets_a_labelled_box_on_the_design_canvas_only()
    {
        var data = new Dictionary<string, string> { ["PRICE"] = "" };
        var truthful = LabelDocumentAdapter.ToRenderLabel(TextDoc(), data);
        Assert.DoesNotContain(truthful.Elements, e => e is RenderPlaceholder);

        var design = LabelDocumentAdapter.ToRenderLabel(TextDoc(), data, showEmptyValues: true);
        var placeholder = Assert.IsType<RenderPlaceholder>(Assert.Single(design.Elements));
        Assert.Equal("{{PRICE}}", placeholder.Caption);
        Assert.True(placeholder.WidthDots >= 70);
        Assert.True(placeholder.HeightDots >= 36);
    }

    [Fact]
    public void A_non_empty_value_is_drawn_as_the_normal_text()
    {
        var data = new Dictionary<string, string> { ["PRICE"] = "9,99" };
        var design = LabelDocumentAdapter.ToRenderLabel(TextDoc(), data, showEmptyValues: true);
        var text = Assert.IsType<RenderText>(Assert.Single(design.Elements));
        Assert.Equal("9,99", text.Text);
    }

    [Fact]
    public void An_empty_variable_barcode_gets_a_labelled_box_on_the_design_canvas()
    {
        var doc = Doc(new BarcodeElement { X = 10, Y = 10, Symbology = BarcodeSymbology.Code128, Data = "{{PRICE}}", Height = 80, ModuleWidth = 2 });
        var data = new Dictionary<string, string> { ["PRICE"] = "" };
        var design = LabelDocumentAdapter.ToRenderLabel(doc, data, showEmptyValues: true);
        var placeholder = Assert.IsType<RenderPlaceholder>(Assert.Single(design.Elements));
        Assert.Equal("{{PRICE}}", placeholder.Caption);
        Assert.True(placeholder.HeightDots >= 40);
    }

    [Fact]
    public void A_plain_empty_text_without_a_variable_is_not_turned_into_a_placeholder()
    {
        var doc = Doc(new TextElement { X = 10, Y = 10, Text = "", FontHeight = 30, FontWidth = 30 });
        var design = LabelDocumentAdapter.ToRenderLabel(doc, null, showEmptyValues: true);
        var text = Assert.IsType<RenderText>(Assert.Single(design.Elements));
        Assert.Equal(string.Empty, text.Text);
    }

    [Fact]
    public void The_preview_cache_shows_the_placeholder_on_the_canvas_but_prints_the_empty_value_truthfully()
    {
        var cache = new PreviewCache(new EditorSession(TextDoc())) { Data = new Dictionary<string, string> { ["PRICE"] = "" } };
        var design = cache.GetDesignLabel();
        var placeholder = Assert.IsType<RenderPlaceholder>(Assert.Single(design.Elements));
        Assert.Equal("{{PRICE}}", placeholder.Caption);

        var printed = cache.RenderPrinted(1.0, out _);
        Assert.NotNull(printed);
        using (printed)
        {
            // No ink where the value is empty: the print path and the print preview must not show the design stand-in.
            Assert.Null(RenderingTestSupport.DarkBounds(printed!.Bitmap));
        }
    }

}
