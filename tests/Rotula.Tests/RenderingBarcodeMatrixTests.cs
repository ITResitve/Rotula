using Rotula.Core.Model;
using Rotula.Rendering;
using Rotula.Rendering.Barcodes;
using Rotula.Rendering.Input;
using ZXing;
using static Rotula.Tests.RenderingTestSupport;

namespace Rotula.Tests;

/// <summary>
/// The barcode decode matrix: every symbology whose preview is drawn by Rotula's own encoder is rendered at each printer
/// resolution (203, 300 and 600 dpi) in all four rotations and decoded back with ZXing.Net. A symbol that only looks right
/// but does not scan would fail here.
/// </summary>
public class RenderingBarcodeMatrixTests
{
    public static TheoryData<BarcodeSymbology, BarcodeFormat, string, string> Shapes => new()
    {
        { BarcodeSymbology.Code128, BarcodeFormat.CODE_128, "ROTULA-12345", "ROTULA-12345" },
        { BarcodeSymbology.Code39, BarcodeFormat.CODE_39, "ABC-123", "ABC-123" },
        { BarcodeSymbology.Code93, BarcodeFormat.CODE_93, "TEST93", "TEST93" },
        { BarcodeSymbology.Ean13, BarcodeFormat.EAN_13, "590123412345", "5901234123457" },
        { BarcodeSymbology.Ean8, BarcodeFormat.EAN_8, "9638507", "96385074" },
        { BarcodeSymbology.UpcA, BarcodeFormat.UPC_A, "03600029145", "036000291452" },
        { BarcodeSymbology.Interleaved2Of5, BarcodeFormat.ITF, "1234567890", "1234567890" },
        { BarcodeSymbology.Codabar, BarcodeFormat.CODABAR, "123456", "123456" },
        { BarcodeSymbology.QrCode, BarcodeFormat.QR_CODE, "https://example.com/rotula?id=42", "https://example.com/rotula?id=42" },
        { BarcodeSymbology.DataMatrix, BarcodeFormat.DATA_MATRIX, "ROTULA DM 123", "ROTULA DM 123" },
        { BarcodeSymbology.Pdf417, BarcodeFormat.PDF_417, "PDF417 sample payload 0123456789", "PDF417 sample payload 0123456789" },
        { BarcodeSymbology.Aztec, BarcodeFormat.AZTEC, "Rotula Aztec 123", "Rotula Aztec 123" },
        { BarcodeSymbology.Msi, BarcodeFormat.MSI, "1234567", "12345674" }, // the MSI reader returns the appended mod-10 check digit
        { BarcodeSymbology.DataBar, BarcodeFormat.RSS_14, "1234567890123", "12345678901231" },
        { BarcodeSymbology.UpcE, BarcodeFormat.UPC_E, "1234500005", "01234558" },
    };

    private static RenderBarcode Shape(BarcodeSymbology s, string data, RenderRotation rotation) => new()
    {
        Symbology = s,
        Data = data,
        ModuleDots = s is BarcodeSymbology.QrCode or BarcodeSymbology.DataMatrix or BarcodeSymbology.Aztec ? 5 : 3,
        HeightDots = s == BarcodeSymbology.Pdf417 ? 12 : 90,
        ShowText = true,
        X = 50,
        Y = 50,
        Rotation = rotation,
    };

    [Theory]
    [MemberData(nameof(Shapes))]
    public void Every_drawn_symbology_scans_at_every_printer_resolution_and_rotation(
        BarcodeSymbology s, BarcodeFormat format, string data, string expected)
    {
        foreach (int dpi in new[] { 203, 300, 600 })
        {
            foreach (RenderRotation rotation in Enum.GetValues<RenderRotation>())
            {
                var label = new RenderLabel(1400, 1400, dpi, [Shape(s, data, rotation)]);
                using var rendered = LabelRenderer.RenderBitmap(label);
                Result? decoded = Decode(rendered.Bitmap, format);
                Assert.True(decoded is not null,
                    $"{s} at {dpi} dpi, rotation {rotation}: the rendered symbol did not decode (format {format}).");
                Assert.Equal(expected, decoded!.Text);
            }
        }
    }

    [Fact]
    public void The_matrix_covers_every_symbology_that_the_designer_draws_itself_for_the_common_decoders()
    {
        // The list is explicit: a new preview encoder must be added here (or consciously left to its placeholder).
        var covered = Shapes.Select(row => (BarcodeSymbology)row[0]).ToHashSet();
        Assert.True(covered.Count >= 12, "the decode matrix lost its cases");
        foreach (var s in new[]
                 {
                     BarcodeSymbology.Code128, BarcodeSymbology.Code39, BarcodeSymbology.Code93, BarcodeSymbology.Ean13,
                     BarcodeSymbology.Ean8, BarcodeSymbology.UpcA, BarcodeSymbology.Interleaved2Of5, BarcodeSymbology.Codabar,
                     BarcodeSymbology.QrCode, BarcodeSymbology.DataMatrix, BarcodeSymbology.Pdf417, BarcodeSymbology.Aztec,
                 })
            Assert.Contains(s, covered);
    }

    [Fact]
    public void Symbols_without_a_preview_encoder_are_not_in_the_decode_matrix()
    {
        foreach (string name in new[] { "MicroPdf417", "Codablock", "MaxiCode", "Tlc39", "Code49" })
        {
            var s = Enum.Parse<BarcodeSymbology>(name);
            var covered = Shapes.Select(row => (BarcodeSymbology)row[0]).ToArray(); Assert.False(covered.Contains(s), s + " has a decode case");
            Assert.False(Rotula.Core.Barcodes.BarcodeCatalog.Get(s).HasPreviewEncoder, s + " is a placeholder in the preview");
        }
    }
}
