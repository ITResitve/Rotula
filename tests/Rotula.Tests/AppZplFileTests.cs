using System.Text;
using Rotula.App.Localization;
using Rotula.App.Services;
using Rotula.App.ViewModels;
using Rotula.Core.Elements;
using Rotula.Core.Model;
using Rotula.Core.Variables;
using Rotula.Files;
using static Rotula.Tests.ZplParserTestSupport;

namespace Rotula.Tests;

/// <summary>
/// Opening and saving .zpl files from the main view-model, with the "ZPL template variables" setting on and off: the file is the label's own
/// file (Save writes it back), and the placeholders in it survive the round trip when the option is on.
/// </summary>
[Collection("App")]
public class AppZplFileTests : IDisposable
{
    private readonly string _dir = AppTestSupport.TempDir();
    private readonly FakeServices _fake = new() { Importer = new CoreZplImporter() };

    private string Path_(string name) => Path.Combine(_dir, name);
    // The tests assert English texts: pin the language, because "auto" would follow this machine's Windows language.
    public AppZplFileTests() => Loc.Instance.SetLanguage("en");

    public void Dispose()
    {
        Loc.Instance.SetLanguage("en");
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    private MainViewModel Create() => new(_fake.Build());

    private string WriteTemplate()
    {
        string path = Path_("etiketa.zpl");
        File.WriteAllBytes(path, File.ReadAllBytes(ImportFixture("template_variables")));
        return path;
    }

    [Fact]
    public void Opening_a_zpl_file_with_the_option_on_keeps_the_placeholders_and_saves_them_back()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        var vm = Create();
        string path = WriteTemplate();

        Assert.True(vm.LoadFile(path));
        Assert.Equal(path, vm.FilePath);
        Assert.False(vm.Session.IsDirty);
        Assert.Single(vm.RecentFiles);

        // What the file carries became prompt variables, and the panel shows the placeholders, not resolved values.
        Assert.Contains(vm.Session.Document.Variables, v => v.Name == "PREVZEM" && v.Kind == VariableKind.Prompt);
        Assert.Contains("{{PREVZEM}}", vm.ZplText, StringComparison.Ordinal);
        Assert.Empty(_fake.Errors);

        // Save writes the same file: a .zpl name means ZPL, and the placeholders stay as written (no _5F escape).
        vm.SaveCommand.Execute(null);
        Assert.Empty(_fake.Errors);
        string saved = File.ReadAllText(path);
        Assert.Contains("{{SIF_ARTIKEL}}#{{SARZA}}", saved, StringComparison.Ordinal);
        Assert.Contains("Sklad. {{SKL}}", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("5F", saved, StringComparison.Ordinal);
        Assert.False(vm.Session.IsDirty);
    }

    [Fact]
    public void Opening_a_template_with_default_values_fills_them_in()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        var vm = Create();
        string path = Path_("defaults.zpl");
        File.WriteAllBytes(path, File.ReadAllBytes(ImportFixture("template_defaults")));

        Assert.True(vm.LoadFile(path));

        // The {{name=value}} lines of the file give the variables their default, so the label shows values at once.
        var artikel = vm.Session.Document.Variables.Single(v => v.Name == "SIF_ARTIKEL");
        Assert.Equal(VariableKind.Prompt, artikel.Kind);
        Assert.Equal("105616", artikel.SampleValue);
        Assert.Equal("ABC d.o.o.", vm.Session.Document.Variables.Single(v => v.Name == "DOBAVITELJ").SampleValue);
        // The panel still shows the template, and the notes say both what was found and what was filled in.
        Assert.Contains("{{SIF_ARTIKEL}}", vm.ZplText, StringComparison.Ordinal);
        Assert.Single(_fake.Infos);
        Assert.Contains("default value", _fake.Infos[0].Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(_fake.Errors);
    }

    [Fact]
    public void Opening_a_zpl_file_with_the_option_off_writes_the_values_only()
    {
        _fake.Settings.Current.ZplTemplateVariables = false;
        var vm = Create();
        string path = Path_("plain.zpl");
        File.WriteAllText(path, "^XA\n^CI28\n^FO10,10^A0N,30,30^FD{{NAME}}^FS\n^XZ\n");

        Assert.True(vm.LoadFile(path));
        Assert.Empty(vm.Session.Document.Variables);

        vm.SaveCommand.Execute(null);
        string saved = File.ReadAllText(path);
        Assert.DoesNotContain("{{", saved, StringComparison.Ordinal);
    }

    [Fact]
    public void Switching_the_option_on_declares_the_variables_of_the_open_label_and_save_as_zpl_writes_them()
    {
        var doc = new LabelDocument();
        doc.Elements.Add(new TextElement { X = 10, Y = 10, Text = "Koda: {{KODA}}" });
        string source = Path_("design.rotula");
        RotulaFileSerializer.Save(doc, source);
        string target = Path_("design.zpl");
        _fake.SavePath = target;

        var vm = Create();
        Assert.True(vm.LoadFile(source));
        Assert.DoesNotContain(vm.Session.Document.Variables, v => v.Name == "KODA");

        vm.UseZplTemplateVariables = true;
        Assert.Contains(vm.Session.Document.Variables, v => v.Name == "KODA" && v.Kind == VariableKind.Prompt);
        // The choice is remembered like every other view setting.
        Assert.True(_fake.Settings.Current.ZplTemplateVariables);

        vm.SaveAsCommand.Execute(null);
        Assert.Empty(_fake.Errors);
        Assert.Equal(target, vm.FilePath);
        string saved = File.ReadAllText(target);
        Assert.Contains("^FDKoda: {{KODA}}^FS", saved, StringComparison.Ordinal);
    }

    [Fact]
    public void Export_zpl_follows_the_option_too()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        _fake.ExportPath = Path_("export.zpl");
        var vm = Create();
        vm.LoadFile(WriteTemplate());

        vm.ExportZplCommand.Execute(null);

        Assert.Empty(_fake.Errors);
        Assert.Contains("{{PREVZEM}}", File.ReadAllText(_fake.ExportPath!), StringComparison.Ordinal);
        // An export is not the label's own file.
        Assert.NotEqual(_fake.ExportPath, vm.FilePath);
    }

    [Fact]
    public void Saving_an_unedited_opened_zpl_writes_the_original_bytes_back_exactly()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        var vm = Create();
        string path = Path_("original.zpl");
        string original = "^XA\r\n^CI28\r\n^FX rocno urejen komentar\r\n^PW800\r\n^FO10,10^A0N,30,30^FDHello   world^FS\r\n^FO10,60^BY2,2,80^BCN,80,Y,N,N^FD123456^FS\r\n^XZ\r\n";
        byte[] originalBytes = new UTF8Encoding(false).GetBytes(original);
        File.WriteAllBytes(path, originalBytes);

        Assert.True(vm.LoadFile(path));
        Assert.False(vm.Session.IsDirty);
        // The generated ZPL is normalised, so writing it would not give the file back as it was.
        Assert.NotEqual(original, vm.ZplText);

        vm.SaveCommand.Execute(null);
        Assert.Empty(_fake.Errors);
        Assert.Equal(originalBytes, File.ReadAllBytes(path));
        Assert.False(vm.Session.IsDirty);
    }

    [Fact]
    public void Exact_source_survives_saving_the_label_as_rotula_and_opening_it_again()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        var vm = Create();
        string zplPath = Path_("original.zpl");
        string original = "^XA\r\n^CI28\r\n^FX rocno urejen komentar\r\n^PW800\r\n^FO10,10^A0N,30,30^FDHello   world^FS\r\n^XZ\r\n";
        byte[] originalBytes = new UTF8Encoding(false).GetBytes(original);
        File.WriteAllBytes(zplPath, originalBytes);

        Assert.True(vm.LoadFile(zplPath));
        string rotulaPath = Path_("shranjeno.rotula");
        _fake.SavePath = rotulaPath;
        vm.SaveAsCommand.Execute(null);
        Assert.Empty(_fake.Errors);
        Assert.Equal(rotulaPath, vm.FilePath);

        // A fresh view-model, as after closing and opening the program: the .rotula carries the original file and its fingerprint.
        var again = Create();
        Assert.True(again.LoadFile(rotulaPath));
        string target = Path_("back.zpl");
        _fake.SavePath = target;
        again.SaveAsCommand.Execute(null);
        Assert.Empty(_fake.Errors);
        Assert.Equal(originalBytes, File.ReadAllBytes(target));
    }

    [Fact]
    public void Editing_after_reopening_a_rotula_makes_save_write_the_generated_zpl_again()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        var vm = Create();
        string zplPath = Path_("original.zpl");
        string original = "^XA\r\n^CI28\r\n^PW800\r\n^FO10,10^A0N,30,30^FDHello   world^FS\r\n^XZ\r\n";
        byte[] originalBytes = new UTF8Encoding(false).GetBytes(original);
        File.WriteAllBytes(zplPath, originalBytes);
        Assert.True(vm.LoadFile(zplPath));
        string rotulaPath = Path_("shranjeno.rotula");
        _fake.SavePath = rotulaPath;
        vm.SaveAsCommand.Execute(null);

        var again = Create();
        Assert.True(again.LoadFile(rotulaPath));
        again.Session.Edit("Undo.Property", d => ((TextElement)d.Elements.OfType<TextElement>().First(e => e.Text.Contains("Hello", StringComparison.Ordinal))).Text = "Changed");
        string target = Path_("back.zpl");
        _fake.SavePath = target;
        again.SaveAsCommand.Execute(null);
        Assert.Empty(_fake.Errors);
        Assert.Contains("Changed", File.ReadAllText(target), StringComparison.Ordinal);
        Assert.NotEqual(originalBytes, File.ReadAllBytes(target));
    }
    [Fact]
    public void Editing_an_opened_zpl_makes_save_write_the_generated_zpl_again()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        var vm = Create();
        string path = Path_("original.zpl");
        string original = "^XA\r\n^CI28\r\n^FX rocno urejen komentar\r\n^FO10,10^A0N,30,30^FDHello   world^FS\r\n^XZ\r\n";
        byte[] originalBytes = new UTF8Encoding(false).GetBytes(original);
        File.WriteAllBytes(path, originalBytes);

        Assert.True(vm.LoadFile(path));
        vm.Session.Edit("Undo.Property", d => ((TextElement)d.Elements.OfType<TextElement>().First(e => e.Text.Contains("Hello", StringComparison.Ordinal))).Text = "Changed");
        Assert.True(vm.Session.IsDirty);

        vm.SaveCommand.Execute(null);
        Assert.Empty(_fake.Errors);
        string saved = File.ReadAllText(path);
        Assert.Contains("Changed", saved, StringComparison.Ordinal);
        Assert.NotEqual(originalBytes, File.ReadAllBytes(path));
    }

    [Fact]
    public void Editing_one_element_keeps_the_rest_of_the_file_exactly_as_it_was()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        var vm = Create();
        string path = Path_("orig.zpl");
        string original = "^XA\r\n^CI28\r\n^FX keep this comment\r\n^PW800\r\n^FO10,10^A0N,30,30^fdHello^fs\r\n^FO10,100^A0N,30,30^fdWorld^fs\r\n^ZZ keep me\r\n^XZ\r\n";
        File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(original));
        Assert.True(vm.LoadFile(path));

        vm.Session.Edit("Undo.Property", d => ((TextElement)d.Elements.OfType<TextElement>().First(e => e.Text == "Hello")).Text = "Changed");
        vm.SaveCommand.Execute(null);
        Assert.Empty(_fake.Errors);
        string saved = File.ReadAllText(path);

        // The edited element's block was replaced...
        Assert.Contains("^FDChanged^FS", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("^FDHello^FS", saved, StringComparison.Ordinal);
        // ...and everything else is still the original text: the untouched lower-case field, the comment and the unknown command.
        Assert.Contains("^FO10,100^A0N,30,30^fdWorld^fs", saved, StringComparison.Ordinal);
        Assert.Contains("^FX keep this comment", saved, StringComparison.Ordinal);
        Assert.Contains("^ZZ keep me", saved, StringComparison.Ordinal);
        Assert.Contains("\r\n", saved, StringComparison.Ordinal);
        Assert.StartsWith("^XA\r\n^CI28\r\n", saved, StringComparison.Ordinal);
    }

    [Fact]
    public void A_minimal_patch_is_still_a_valid_label_and_further_edits_patch_the_original_again()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        var vm = Create();
        string path = Path_("orig.zpl");
        string original = "^XA\r\n^CI28\r\n^PW800\r\n^FO10,10^A0N,30,30^fdHello^fs\r\n^FO10,100^A0N,30,30^fdWorld^fs\r\n^XZ\r\n";
        File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(original));
        Assert.True(vm.LoadFile(path));

        vm.Session.Edit("Undo.Property", d => ((TextElement)d.Elements.OfType<TextElement>().First(e => e.Text == "Hello")).Text = "One");
        vm.SaveCommand.Execute(null);
        Assert.Contains("^FDOne^FS", File.ReadAllText(path), StringComparison.Ordinal);

        vm.Session.Edit("Undo.Property", d => ((TextElement)d.Elements.OfType<TextElement>().First(e => e.Text == "Hello" || e.Text == "One")).Text = "Two");
        vm.SaveCommand.Execute(null);
        Assert.Empty(_fake.Errors);
        string saved = File.ReadAllText(path);
        Assert.Contains("^FDTwo^FS", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("^FDOne^FS", saved, StringComparison.Ordinal);
        Assert.Contains("^fdWorld^fs", saved, StringComparison.Ordinal);
        Assert.StartsWith("^XA\r\n^CI28\r\n", saved, StringComparison.Ordinal);
    }

    [Fact]
    public void Deleting_an_element_removes_only_its_block()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        var vm = Create();
        string path = Path_("orig.zpl");
        string original = "^XA\r\n^CI28\r\n^PW800\r\n^FO10,10^A0N,30,30^FDHello^FS\r\n^FO10,100^A0N,30,30^fdWorld^fs\r\n^XZ\r\n";
        File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(original));
        Assert.True(vm.LoadFile(path));

        vm.Session.Edit("Undo.Property", d => d.Elements.Remove(d.Elements.OfType<TextElement>().First(e => e.Text == "Hello")));
        vm.SaveCommand.Execute(null);
        Assert.Empty(_fake.Errors);
        string saved = File.ReadAllText(path);
        Assert.DoesNotContain("Hello", saved, StringComparison.Ordinal);
        Assert.Contains("^FO10,100^A0N,30,30^fdWorld^fs", saved, StringComparison.Ordinal);
    }

    [Fact]
    public void Adding_an_element_falls_back_to_a_whole_generated_label()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        var vm = Create();
        string path = Path_("orig.zpl");
        string original = "^XA\r\n^CI28\r\n^PW800\r\n^FO10,10^A0N,30,30^fdHello^fs\r\n^XZ\r\n";
        File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(original));
        Assert.True(vm.LoadFile(path));

        vm.Session.Edit("Undo.Property", d => d.Elements.Add(new TextElement { X = 10, Y = 80, Text = "New", FontId = '0', FontHeight = 30, FontWidth = 30 }));
        vm.SaveCommand.Execute(null);
        Assert.Empty(_fake.Errors);
        string saved = File.ReadAllText(path);
        Assert.Contains("New", saved, StringComparison.Ordinal);
        // Not a patch: the standard generated form is written (upper-case commands, LF line endings).
        Assert.Contains("^FDHello^FS", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("\r\n", saved, StringComparison.Ordinal);
    }


    [Fact]
    public void Editing_after_reopening_a_rotula_still_patches_only_the_changed_element()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        var vm = Create();
        string zplPath = Path_("original.zpl");
        string original = "^XA\r\n^CI28\r\n^PW800\r\n^FO10,10^A0N,30,30^fdHello^fs\r\n^FO10,100^A0N,30,30^fdWorld^fs\r\n^XZ\r\n";
        File.WriteAllBytes(zplPath, new UTF8Encoding(false).GetBytes(original));
        Assert.True(vm.LoadFile(zplPath));
        string rotulaPath = Path_("saved.rotula");
        _fake.SavePath = rotulaPath;
        vm.SaveAsCommand.Execute(null);
        Assert.Empty(_fake.Errors);

        var again = Create();
        Assert.True(again.LoadFile(rotulaPath));
        again.Session.Edit("Undo.Property", d => ((TextElement)d.Elements.OfType<TextElement>().First(e => e.Text == "Hello")).Text = "Changed");
        string target = Path_("back.zpl");
        _fake.SavePath = target;
        again.SaveAsCommand.Execute(null);
        Assert.Empty(_fake.Errors);
        string saved = File.ReadAllText(target);
        Assert.Contains("^FDChanged^FS", saved, StringComparison.Ordinal);
        Assert.Contains("^fdWorld^fs", saved, StringComparison.Ordinal);
        Assert.StartsWith("^XA\r\n^CI28\r\n", saved, StringComparison.Ordinal);
    }

}
