using System.Text.Json;
using Rotula.Core.Elements;
using Rotula.Core.Imaging;
using Rotula.Core.Model;
using Rotula.Core.Zpl;
using Rotula.Files;
using Rotula.Rendering.Input;

namespace Rotula.Tests;

/// <summary>A variable image takes its file path from the record; the static image is the fallback.</summary>
public class VariableImageTests
{
    private static GrayscaleBitmap Bitmap(byte shade, int w = 4, int h = 4) => new(w, h, Enumerable.Repeat(shade, w * h).ToArray());

    [Fact]
    public void A_path_template_is_filled_from_the_record_and_the_file_is_loaded()
    {
        var fallback = Bitmap(255);
        var loaded = Bitmap(0);
        var image = new ImageElement { Source = fallback, SourceTemplate = @"C:\img\{{sku}}.png", WidthDots = 4, HeightDots = 4 };
        var doc = CoreTestSupport.NewDoc(image);
        var data = new Dictionary<string, string> { ["sku"] = "A1" };
        ImageFileSource.Loader = p => p == @"C:\img\A1.png" ? loaded : null;
        try
        {
            var resolved = ImageFileSource.Resolve(image, doc, data);
            Assert.Same(loaded, resolved.Source);
            Assert.Equal(@"C:\img\{{sku}}.png", resolved.SourceTemplate); // the template is kept for other records
        }
        finally { ImageFileSource.Loader = null; }
    }

    [Fact]
    public void A_missing_file_or_an_empty_path_keeps_the_static_fallback()
    {
        var fallback = Bitmap(200);
        var image = new ImageElement { Source = fallback, SourceTemplate = @"C:\img\{{sku}}.png", WidthDots = 4, HeightDots = 4 };
        var doc = CoreTestSupport.NewDoc(image);
        ImageFileSource.Loader = _ => null;
        try
        {
            Assert.Same(fallback, ImageFileSource.Resolve(image, doc, new Dictionary<string, string> { ["sku"] = "missing" }).Source);
            Assert.Same(fallback, ImageFileSource.Resolve(image, doc, new Dictionary<string, string> { ["sku"] = "" }).Source);
        }
        finally { ImageFileSource.Loader = null; }
        Assert.Same(image, ImageFileSource.Resolve(image, doc, new Dictionary<string, string> { ["sku"] = "A1" })); // no loader: fallback
    }

    [Fact]
    public void The_generator_embeds_the_image_loaded_for_the_record()
    {
        var fallback = Bitmap(255);
        var image = new ImageElement { X = 10, Y = 10, Source = fallback, SourceTemplate = "{{pic}}", WidthDots = 4, HeightDots = 4 };
        var doc = CoreTestSupport.NewDoc(image);
        ImageFileSource.Loader = p => p == "dark" ? Bitmap(0) : p == "light" ? Bitmap(255) : null;
        try
        {
            var dark = ZplGenerator.Generate(doc, new Dictionary<string, string> { ["pic"] = "dark" });
            var light = ZplGenerator.Generate(doc, new Dictionary<string, string> { ["pic"] = "light" });
            var missing = ZplGenerator.Generate(doc, new Dictionary<string, string> { ["pic"] = "missing" });
            Assert.False(dark.HasErrors, string.Join("; ", dark.Issues));
            Assert.False(light.HasErrors, string.Join("; ", light.Issues));
            Assert.False(missing.HasErrors, string.Join("; ", missing.Issues));
            Assert.Contains("^GFA,", dark.Zpl);
            Assert.NotEqual(dark.Zpl, light.Zpl); // the file changed the printed dots
            var noTemplate = new ImageElement { X = 10, Y = 10, Source = fallback, WidthDots = 4, HeightDots = 4 };
            var plain = ZplGenerator.Generate(CoreTestSupport.NewDoc(noTemplate));
            Assert.Equal(plain.Zpl, missing.Zpl);  // a missing file prints the static fallback
        }
        finally { ImageFileSource.Loader = null; }
    }

    [Fact]
    public void The_preview_uses_the_resolved_image_and_falls_back_when_the_file_is_missing()
    {
        var fallback = Bitmap(255, 4, 4);
        var loaded = Bitmap(0, 6, 4);
        var image = new ImageElement { X = 10, Y = 10, Source = fallback, SourceTemplate = "{{pic}}" };
        var doc = CoreTestSupport.NewDoc(image);
        ImageFileSource.Loader = p => p == "six" ? loaded : null;
        try
        {
            var shown = Assert.IsType<RenderImage>(Assert.Single(LabelDocumentAdapter.ToRenderLabel(doc, new Dictionary<string, string> { ["pic"] = "six" }).Elements));
            Assert.Equal(6, shown.WidthDots);
            var fallbackShown = Assert.IsType<RenderImage>(Assert.Single(LabelDocumentAdapter.ToRenderLabel(doc, new Dictionary<string, string> { ["pic"] = "missing" }).Elements));
            Assert.Equal(4, fallbackShown.WidthDots);
        }
        finally { ImageFileSource.Loader = null; }
    }

    [Fact]
    public void SourceTemplate_is_saved_in_version_14_and_restored()
    {
        var doc = CoreTestSupport.NewDoc(new ImageElement { Source = Bitmap(128), SourceTemplate = @"pictures\\{{sku}}.png", WidthDots = 4, HeightDots = 4 });
        string json = RotulaFileSerializer.Serialize(doc);
        using (var parsed = JsonDocument.Parse(json)) Assert.Equal(14, parsed.RootElement.GetProperty("formatVersion").GetInt32());
        var back = RotulaFileSerializer.Deserialize(json);
        Assert.Equal(@"pictures\\{{sku}}.png", Assert.IsType<ImageElement>(Assert.Single(back.Elements)).SourceTemplate);
    }
}
