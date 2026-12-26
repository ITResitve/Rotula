using System.Text.Json;
using Rotula.Core.Elements;
using Rotula.Core.Model;
using Rotula.Core.Variables;
using Rotula.Core.Zpl;
using Rotula.Rendering.Input;

namespace Rotula.Tests;

/// <summary>The contents mask: it reformats only what is printed, without changing the data.</summary>
public class ContentMaskTests
{
    [Theory]
    [InlineData("AD951", "**C - ** /*/", "ADC - 95 /1/")]
    [InlineData("AD951", "**C - ** /*/", "ADC - 95 /1/")]
    [InlineData("ABCD", "**", "ABCD")]
    [InlineData("AB", "xx", "xxAB")]
    [InlineData("1234", "**-**", "12-34")]
    [InlineData("1234", "****", "1234")]
    [InlineData("anything", "", "anything")]
    public void Apply_formats_the_text(string text, string mask, string expected) => Assert.Equal(expected, ContentMask.Apply(text, mask));

    [Fact]
    public void Data_Beyond_The_Last_Placeholder_Is_Added_At_The_End()
        => Assert.Equal("LOT-AD951", ContentMask.Apply("AD951", "LOT-"));

    [Fact]
    public void Mask_is_stored_as_null_when_empty_and_clipped_to_its_limit()
    {
        Assert.Null(ContentMask.Normalize(null));
        Assert.Null(ContentMask.Normalize(""));
        Assert.Equal("**", ContentMask.Normalize("**"));
        Assert.Equal(ContentMask.MaxLength, ContentMask.Normalize(new string('*', 500))!.Length);
    }

    [Fact]
    public void Mask_on_a_text_field_changes_the_printed_text_after_variables_are_filled_in()
    {
        var doc = CoreTestSupport.NewDoc(new TextElement { X = 10, Y = 10, Text = "{{code}}", ContentMask = "**C - ** /*/" });
        doc.Variables.Add(new LabelVariable("code", "AD951"));
        string zpl = CoreTestSupport.Zpl(doc);
        Assert.Contains("^FDADC - 95 /1/^FS", zpl);
        Assert.DoesNotContain("^FDAD951^FS", zpl);
    }

    [Fact]
    public void Mask_on_a_barcode_leaves_the_encoded_data_alone_and_prints_the_mask_as_the_human_readable_line()
    {
        var doc = CoreTestSupport.NewDoc(new BarcodeElement
        {
            X = 10, Y = 10, Symbology = BarcodeSymbology.Code128, Data = "AD951", ContentMask = "**C - ** /*/", Height = 80, ModuleWidth = 2,
        });
        string zpl = CoreTestSupport.Zpl(doc);
        Assert.Contains("^FDAD951^FS", zpl);          // the barcode still encodes the original data
        Assert.Contains("^FDADC - 95 /1/^FS", zpl);   // and its HRI is the masked text, as its own field
        Assert.Contains("^A0N,30,30^FDADC - 95 /1/^FS", zpl); // uses the label's default printer font
        var result = ZplGenerator.Generate(doc);
        Assert.False(result.HasErrors, string.Join(", ", result.Issues));
    }

    [Fact]
    public void Mask_on_a_barcode_does_not_apply_when_the_barcode_has_no_human_readable_line()
    {
        var doc = CoreTestSupport.NewDoc(new BarcodeElement
        {
            X = 10, Y = 10, Symbology = BarcodeSymbology.Code128, Data = "AD951", ContentMask = "**C - ** /*/", Height = 80, ModuleWidth = 2, HumanReadable = false,
        });
        string zpl = CoreTestSupport.Zpl(doc);
        Assert.Contains("^FDAD951^FS", zpl);
        Assert.DoesNotContain("^FDADC - 95 /1/^FS", zpl);
    }

    [Fact]
    public void Preview_shows_the_masked_human_readable_text_but_keeps_the_encoded_data()
    {
        var doc = CoreTestSupport.NewDoc(new BarcodeElement
        {
            X = 10, Y = 10, Symbology = BarcodeSymbology.Code128, Data = "AD951", ContentMask = "**C - ** /*/", Height = 80, ModuleWidth = 2,
        });
        var label = LabelDocumentAdapter.ToRenderLabel(doc);
        var barcode = Assert.IsType<RenderBarcode>(Assert.Single(label.Elements));
        Assert.Equal("AD951", barcode.Data);
        Assert.Equal("ADC - 95 /1/", barcode.HumanReadableText);
        Assert.True(barcode.ShowText);
    }

    [Fact]
    public void Preview_does_not_apply_the_barcode_mask_when_the_printer_keeps_its_own_hri()
    {
        var doc = CoreTestSupport.NewDoc(new BarcodeElement
        {
            X = 10, Y = 10, Symbology = BarcodeSymbology.Code128, Data = "AD951", ContentMask = "**C - ** /*/", Height = 80, ModuleWidth = 2,
            Rotation = FieldRotation.Rotated90,
        });
        var barcode = Assert.IsType<RenderBarcode>(Assert.Single(LabelDocumentAdapter.ToRenderLabel(doc).Elements));
        Assert.Null(barcode.HumanReadableText);
    }

    [Fact]
    public void ContentMask_is_saved_in_version_13_and_restored()
    {
        var text = new TextElement { X = 10, Y = 10, Text = "AD951", ContentMask = "**C - ** /*/" };
        var barcode = new BarcodeElement
        {
            X = 10, Y = 100, Symbology = BarcodeSymbology.Code128, Data = "AD951", Height = 80, ModuleWidth = 2, ContentMask = "**-**",
        };
        var doc = CoreTestSupport.NewDoc(text, barcode);
        string json = Rotula.Files.RotulaFileSerializer.Serialize(doc);
        using (var parsed = JsonDocument.Parse(json)) Assert.Equal(13, parsed.RootElement.GetProperty("formatVersion").GetInt32());
        var back = Rotula.Files.RotulaFileSerializer.Deserialize(json);
        Assert.Equal("**C - ** /*/", Assert.IsType<TextElement>(back.Elements[0]).ContentMask);
        Assert.Equal("**-**", Assert.IsType<BarcodeElement>(back.Elements[1]).ContentMask);
    }

    [Fact]
    public void ALabel_Without_A_Mask_Is_Not_Stamped_Version_13()
    {
        var doc = CoreTestSupport.NewDoc(new TextElement { X = 10, Y = 10, Text = "plain" });
        using var parsed = JsonDocument.Parse(Rotula.Files.RotulaFileSerializer.Serialize(doc));
        Assert.True(parsed.RootElement.GetProperty("formatVersion").GetInt32() < 13);
    }
}
