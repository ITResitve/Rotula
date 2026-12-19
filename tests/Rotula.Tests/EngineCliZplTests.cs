using System.Text;
using System.Text.Json;
using Rotula.Cli;
using Rotula.Core.Elements;
using Rotula.Core.Model;
using Rotula.Engine;

namespace Rotula.Tests;

/// <summary>The <c>rotula zpl</c> commands: inspect, validate, roundtrip and diff. They never print; only the file is read.</summary>
public class EngineCliZplTests : IDisposable
{
    private readonly string _dir = AppTestSupport.TempDir();

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    private string File_(string name, string text)
    {
        string path = Path.Combine(_dir, name);
        File.WriteAllText(path, text, new UTF8Encoding(false));
        return path;
    }

    private static async Task<(int Code, string Out, string Err)> Exec(params string[] args)
    {
        var o = new StringWriter();
        var e = new StringWriter();
        int code = await CliApp.RunAsync(args, new CliHost
        {
            Print = null!,
            Policy = Rotula.Files.Policy.RotulaPolicy.None,
            Rasterizer = null,
            BaseDirectory = AppTestSupport.TempDir(),
            Out = o,
            Error = e,
            DefaultLanguage = "en",
        });
        return (code, o.ToString(), e.ToString());
    }

    private static string NewZpl()
    {
        var doc = CoreTestSupport.NewDoc(
            new TextElement { X = 10, Y = 20, Text = "Hello", FontHeight = 30, FontWidth = 30 },
            new BarcodeElement { X = 10, Y = 70, Symbology = BarcodeSymbology.Code128, Data = "ABC-123", Height = 60, ModuleWidth = 2 });
        return CoreTestSupport.Zpl(doc);
    }

    [Fact]
    public async Task Inspect_ListsTheLabelsElementsAndNotices_AsJson()
    {
        string path = File_("inspect.zpl", "^XA^PW400^LL200^CI28^FO10,10^A0N,30,30^FDHi^FS^ZZ^XZ");
        var (code, output, _) = await Exec("zpl", "inspect", path, "--json");
        Assert.Equal(0, code);
        using var json = JsonDocument.Parse(output);
        Assert.Equal(1, json.RootElement.GetProperty("labels").GetInt32());
        Assert.Equal(2, json.RootElement.GetProperty("elements").GetInt32()); // the text field and the kept raw ^ZZ command
        Assert.Equal(400, json.RootElement.GetProperty("width").GetInt32());
        Assert.Equal(200, json.RootElement.GetProperty("height").GetInt32());
        var notices = json.RootElement.GetProperty("notices");
        Assert.Contains(notices.EnumerateArray(), n => n.GetProperty("key").GetString() == "Import.Command.Unknown" && n.GetProperty("problem").GetBoolean());
    }

    [Fact]
    public async Task Validate_ReturnsZeroForACleanLabel_AndThreeWhenACommandIsNotModelled()
    {
        string clean = File_("clean.zpl", "^XA^PW400^LL200^CI28^FO10,10^A0N,30,30^FDHi^FS^XZ");
        var ok = await Exec("zpl", "validate", clean, "--json");
        Assert.Equal(0, ok.Code);
        using (var json = JsonDocument.Parse(ok.Out))
            Assert.True(json.RootElement.GetProperty("valid").GetBoolean());

        string unknown = File_("unknown.zpl", "^XA^PW400^LL200^FO10,10^FDx^FS^ZZ^XZ");
        var bad = await Exec("zpl", "validate", unknown);
        Assert.Equal(ExitCodes.InvalidLabel, bad.Code);
        Assert.Contains("Import.Command.Unknown", bad.Out);
    }

    [Fact]
    public async Task RoundTrip_OfCanonicalZpl_IsExactAndStable_AndWritesTheOutput()
    {
        string zplText = NewZpl();
        string path = File_("canonical.zpl", zplText);
        string outPath = Path.Combine(_dir, "out.zpl");
        var (code, output, _) = await Exec("zpl", "roundtrip", path, "--output", outPath, "--json");
        Assert.Equal(0, code);
        using var json = JsonDocument.Parse(output);
        Assert.True(json.RootElement.GetProperty("exact").GetBoolean());
        Assert.True(json.RootElement.GetProperty("stable").GetBoolean());
        Assert.Equal(zplText, File.ReadAllText(outPath));
    }

    [Fact]
    public async Task RoundTrip_WithTemplateKeepsThePlaceholders()
    {
        string path = File_("template.zpl", "^XA^PW400^LL200^FO10,10^A0N,30,30^FDHi {{NAME}}^FS^XZ");
        string outPath = Path.Combine(_dir, "template-out.zpl");
        var (code, output, _) = await Exec("zpl", "roundtrip", path, "--template", "--output", outPath, "--json");
        Assert.Equal(0, code);
        using var json = JsonDocument.Parse(output);
        Assert.True(json.RootElement.GetProperty("stable").GetBoolean());
        Assert.Contains("{{NAME}}", File.ReadAllText(outPath));
    }

    [Fact]
    public async Task Diff_IsQuietForEqualFiles_AndShowsTheChangedLines()
    {
        string a = File_("a.zpl", "^XA\n^FO10,10^FDold^FS\n^XZ\n");
        string same = File_("same.zpl", "^XA\r\n^FO10,10^FDold^FS\r\n^XZ\r\n");
        var equal = await Exec("zpl", "diff", a, same);
        Assert.Equal(0, equal.Code);
        Assert.Contains("identical", equal.Out);

        string b = File_("b.zpl", "^XA\n^FO10,10^FDnew^FS\n^XZ\n");
        var different = await Exec("zpl", "diff", a, b);
        Assert.Equal(ExitCodes.Failed, different.Code);
        Assert.Contains("-^FO10,10^FDold^FS", different.Out);
        Assert.Contains("+^FO10,10^FDnew^FS", different.Out);
    }

    [Fact]
    public async Task HelpMentionsTheZplCommands()
    {
        var (code, output, _) = await Exec("help");
        Assert.Equal(0, code);
        Assert.Contains("rotula zpl inspect", output);
    }

    [Fact]
    public async Task MissingFile_IsAFailedRead_NotACrash()
    {
        var (code, _, err) = await Exec("zpl", "inspect", Path.Combine(_dir, "nope.zpl"));
        Assert.Equal(ExitCodes.Failed, code);
        Assert.Contains("Cannot read", err);
    }
}
