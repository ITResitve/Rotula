using System.Text.Json;
using Rotula.Core.Elements;
using Rotula.Core.Model;
using Rotula.Files;

namespace Rotula.Tests;

/// <summary>
/// A .rotula can carry the original ZPL file (bytes, a fingerprint of the generated template ZPL and the template option it
/// was opened with) so that an untouched imported label is still saved back byte for byte after reopening the program.
/// </summary>
public class ZplSourceStorageTests
{
    [Fact]
    public void A_rotula_with_a_source_zpl_keeps_it_and_stamps_version_12()
    {
        var doc = CoreTestSupport.NewDoc(new TextElement { X = 10, Y = 10, Text = "Hello" });
        string json = RotulaFileSerializer.Serialize(doc, null, null, "AAECAwQ=", "fingerprint", true);
        using var parsed = JsonDocument.Parse(json);
        Assert.Equal(RotulaFileSerializer.ZplSourceFormatVersion, parsed.RootElement.GetProperty("formatVersion").GetInt32());
        Assert.Equal(RotulaFileSerializer.VariableImageFormatVersion, RotulaFileSerializer.CurrentFormatVersion);

        var content = RotulaFileSerializer.DeserializeFile(json);
        Assert.Equal("AAECAwQ=", content.SourceZpl);
        Assert.Equal("fingerprint", content.SourceZplFingerprint);
        Assert.True(content.SourceZplTemplateMode);
        Assert.Equal("Hello", Assert.IsType<TextElement>(Assert.Single(content.Document.Elements)).Text);

        // Without a source the file stays at the lowest version, so older builds still open it.
        var plain = JsonDocument.Parse(RotulaFileSerializer.Serialize(doc));
        Assert.Equal(1, plain.RootElement.GetProperty("formatVersion").GetInt32());
        var plainContent = RotulaFileSerializer.DeserializeFile(RotulaFileSerializer.Serialize(doc));
        Assert.Null(plainContent.SourceZpl);
        Assert.Null(plainContent.SourceZplFingerprint);

        // A file that still carries a source keeps it through a full save/load round trip.
        var again = RotulaFileSerializer.Serialize(content.Document, null, null, content.SourceZpl, content.SourceZplFingerprint, content.SourceZplTemplateMode);
        Assert.Equal(content.SourceZpl, RotulaFileSerializer.DeserializeFile(again).SourceZpl);
    }

    [Fact]
    public void Source_fields_are_ignored_when_the_file_does_not_have_them()
    {
        var content = RotulaFileSerializer.DeserializeFile("{\"formatVersion\":11,\"label\":{},\"elements\":[]}");
        Assert.Null(content.SourceZpl);
        Assert.True(content.SourceZplTemplateMode);
    }
}
