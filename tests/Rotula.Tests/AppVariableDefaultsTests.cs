using Rotula.App.Editing;
using Rotula.App.Localization;
using Rotula.App.Services;
using Rotula.App.ViewModels;
using Rotula.Core.Elements;
using Rotula.Core.Model;
using Rotula.Core.Variables;
using static Rotula.Tests.ZplParserTestSupport;

namespace Rotula.Tests;

/// <summary>
/// The "Default values" dialog and the default boxes under an element's content: the label properties offer the dialog when the label has
/// variables, and a text or barcode with placeholders shows one box per placeholder and stores what is typed at once.
/// </summary>
[Collection("App")]
public class AppVariableDefaultsTests : IDisposable
{
    private readonly string _dir = AppTestSupport.TempDir();
    private readonly FakeServices _fake = new() { Importer = new CoreZplImporter() };

    // The tests assert English texts: pin the language, because "auto" would follow this machine's Windows language.
    public AppVariableDefaultsTests() => Loc.Instance.SetLanguage("en");

    public void Dispose()
    {
        Loc.Instance.SetLanguage("en");
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    private MainViewModel Create() => new(_fake.Build());

    private static T Row<T>(PropertyPanelViewModel p, string labelKey) where T : PropertyRow =>
        p.Rows.OfType<T>().First(r => r.LabelKey == labelKey);

    [Fact]
    public void The_label_properties_offer_the_dialog_only_when_there_are_variables()
    {
        var withVariables = new LabelDocument();
        withVariables.Variables.Add(new LabelVariable("Sku", "ABC"));
        var p = new PropertyPanelViewModel(new EditorSession(withVariables), editVariableDefaults: () => { });
        Assert.Equal("Prop.VariableDefaults", Row<ActionRow>(p, "Prop.VariableDefaults").LabelKey);
        // The plain "name=sample" box stays: the dialog is an addition, not a replacement.
        Assert.Equal("Prop.Variables", Row<TextRow>(p, "Prop.Variables").LabelKey);

        var without = new PropertyPanelViewModel(new EditorSession(new LabelDocument()), editVariableDefaults: () => { });
        Assert.DoesNotContain(without.Rows, r => r.LabelKey == "Prop.VariableDefaults");
    }

    [Fact]
    public void The_dialog_lists_every_variable_with_its_kind_and_value()
    {
        var doc = new LabelDocument();
        doc.Variables.Add(new LabelVariable("Sku", "ABC-1"));
        doc.Variables.Add(new LabelVariable("Qty", "5") { Kind = VariableKind.Prompt, Prompt = new PromptVariableOptions() });

        var vm = new VariableDefaultsViewModel(doc.Variables);

        Assert.Equal(new[] { "Sku", "Qty" }, vm.Rows.Select(r => r.Name).ToArray());
        Assert.Equal(new[] { "ABC-1", "5" }, vm.Rows.Select(r => r.Value).ToArray());
        Assert.Equal(VariableKind.Text, vm.Rows[0].Kind);
        Assert.Equal(VariableKind.Prompt, vm.Rows[1].Kind);
        Assert.False(vm.Accepted);
        vm.Accept();
        Assert.True(vm.Accepted);
        Assert.Equal(new[] { ("Sku", "ABC-1"), ("Qty", "5") }, vm.Values.ToArray());
    }

    [Fact]
    public void Editing_the_defaults_fills_the_label_and_is_one_undo_step()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        string path = Path.Combine(_dir, "template.zpl");
        File.WriteAllBytes(path, File.ReadAllBytes(ImportFixture("template_variables")));
        var vm = Create();
        Assert.True(vm.LoadFile(path));
        Assert.All(vm.Session.Document.Variables.Where(v => v.Kind == VariableKind.Prompt), v => Assert.Equal(string.Empty, v.SampleValue));

        _fake.ToolDialogs.OnVariableDefaults = dialog =>
        {
            Assert.Equal(10, dialog.Rows.Count);
            Assert.Contains(dialog.Rows, r => r.Name == "SIF_ARTIKEL");
            dialog.Rows.Single(r => r.Name == "SIF_ARTIKEL").Value = "105616";
            dialog.Rows.Single(r => r.Name == "SKL").Value = "GLAVNI";
            dialog.Accept();
        };
        Row<ActionRow>(vm.Properties, "Prop.VariableDefaults").RunCommand.Execute(null);

        Assert.Equal("105616", vm.Session.Document.Variables.Single(v => v.Name == "SIF_ARTIKEL").SampleValue);
        Assert.Equal("GLAVNI", vm.Session.Document.Variables.Single(v => v.Name == "SKL").SampleValue);
        // The label now shows the values (the preview resolves prompts to their default, which is the sample here).
        var preview = VariableEngine.BuildPreviewData(vm.Session.Document, new VariableContext());
        Assert.Equal("105616", preview["SIF_ARTIKEL"]);
        Assert.Equal("GLAVNI", preview["SKL"]);
        // The template in the ZPL panel keeps the placeholders, and the status line says what happened.
        Assert.Contains("{{SIF_ARTIKEL}}", vm.ZplText, StringComparison.Ordinal);
        Assert.Equal("Undo.VariableDefaults", vm.Session.Undo.NextUndoKey);

        vm.UndoCommand.Execute(null);
        Assert.Equal(string.Empty, vm.Session.Document.Variables.Single(v => v.Name == "SIF_ARTIKEL").SampleValue);
    }

    [Fact]
    public void Cancelling_the_dialog_changes_nothing()
    {
        _fake.Settings.Current.ZplTemplateVariables = true;
        string path = Path.Combine(_dir, "template.zpl");
        File.WriteAllBytes(path, File.ReadAllBytes(ImportFixture("template_variables")));
        var vm = Create();
        Assert.True(vm.LoadFile(path));

        _fake.ToolDialogs.OnVariableDefaults = dialog => dialog.Rows[0].Value = "SHOULD NOT STICK";
        Row<ActionRow>(vm.Properties, "Prop.VariableDefaults").RunCommand.Execute(null);

        Assert.Single(_fake.ToolDialogs.VariableDefaultsDialogs);
        Assert.All(vm.Session.Document.Variables.Where(v => v.Kind == VariableKind.Prompt), v => Assert.Equal(string.Empty, v.SampleValue));
        Assert.Null(vm.Session.Undo.NextUndoKey);
    }

    [Fact]
    public void A_text_or_barcode_shows_a_box_for_every_placeholder_under_its_content()
    {
        var text = new TextElement { Text = "Šifra {{SIF}} / {{KOL}}", X = 10, Y = 10 };
        var barcode = new BarcodeElement { Data = "{{SIF}}#{{SARZA}}", X = 10, Y = 100 };
        var s = AppTestSupport.Session(text, barcode);
        s.Document.Variables.Add(new LabelVariable("SIF", ""));
        s.Document.Variables.Add(new LabelVariable("KOL", "5"));
        s.Document.Variables.Add(new LabelVariable("SARZA", "2026-01"));

        s.Select(text);
        var panel = new PropertyPanelViewModel(s);
        var row = panel.Rows.OfType<ElementDefaultsRow>().Single();
        Assert.True(row.HasItems);
        Assert.Equal(new[] { "SIF", "KOL" }, row.Items.Select(i => i.Name).ToArray());
        Assert.Equal(new[] { "", "5" }, row.Items.Select(i => i.Value).ToArray());

        s.Select(barcode);
        var barcodeRow = panel.Rows.OfType<ElementDefaultsRow>().Single();
        Assert.Equal(new[] { "SIF", "SARZA" }, barcodeRow.Items.Select(i => i.Name).ToArray());
        Assert.Equal(new[] { "", "2026-01" }, barcodeRow.Items.Select(i => i.Value).ToArray());

        // A shape has no content and no boxes.
        s.Select(null);
        Assert.DoesNotContain(panel.Rows, r => r is ElementDefaultsRow);
    }

    [Fact]
    public void Typing_a_default_under_the_content_stores_it_at_once_and_creates_a_missing_variable()
    {
        var text = new TextElement { Text = "Koda {{NOVA}}", X = 10, Y = 10 };
        var s = AppTestSupport.Session(text);
        s.Select(text);
        var panel = new PropertyPanelViewModel(s);
        var row = panel.Rows.OfType<ElementDefaultsRow>().Single();

        // The placeholder has a box even before a variable is declared for it.
        Assert.True(row.HasItems);
        Assert.Equal(string.Empty, row.Items[0].Value);

        row.Items[0].Value = "ABC-1";

        var variable = s.Document.Variables.Single(v => v.Name == "NOVA");
        Assert.Equal("ABC-1", variable.SampleValue);
        Assert.Equal(VariableKind.Text, variable.Kind);
        Assert.Equal("Undo.VariableDefaults", s.Undo.NextUndoKey);
    }

    [Fact]
    public void A_new_placeholder_in_the_content_gets_its_box_without_the_panel_being_rebuilt()
    {
        var text = new TextElement { Text = "{{A}}", X = 10, Y = 10 };
        var s = AppTestSupport.Session(text);
        s.Document.Variables.Add(new LabelVariable("A", "1"));
        s.Select(text);
        var panel = new PropertyPanelViewModel(s);
        var row = panel.Rows.OfType<ElementDefaultsRow>().Single();
        Assert.Equal(new[] { "A" }, row.Items.Select(i => i.Name).ToArray());

        // Edit the content the way the content row does: one undoable edit on the document, then the panel refreshes its rows.
        s.Edit("Undo.Property", d => FieldsViewModel.SetContent(d, 0, "{{A}}-{{B}}"));

        Assert.Equal(new[] { "A", "B" }, row.Items.Select(i => i.Name).ToArray());
        Assert.Same(row, panel.Rows.OfType<ElementDefaultsRow>().Single()); // the same row, so the content box keeps its focus
        Assert.Equal(new[] { "1", "" }, row.Items.Select(i => i.Value).ToArray());
    }

    [Fact]
    public void A_plain_text_keeps_its_format_block_next_to_the_content_and_gets_the_boxes_when_a_placeholder_is_typed()
    {
        var text = new TextElement { Text = "Samo besedilo", X = 10, Y = 10 };
        var s = AppTestSupport.Session(text);
        s.Select(text);
        var panel = new PropertyPanelViewModel(s);

        // No placeholder: no empty section, and the formatting block stays right under the content.
        Assert.DoesNotContain(panel.Rows, r => r is ElementDefaultsRow);
        var keys = panel.Rows.Select(r => r.LabelKey).ToList();
        Assert.Equal("Prop.Text", keys[1]);
        Assert.Equal("Panel.Format", keys[2]);

        // The user types a placeholder into the content: the boxes appear under the content without a rebuild.
        s.Edit("Undo.Property", d => FieldsViewModel.SetContent(d, 0, "Samo {{BESEDILO}}"));

        var row = panel.Rows.OfType<ElementDefaultsRow>().Single();
        Assert.Equal("BESEDILO", row.Items.Single().Name);
        Assert.Equal("Panel.ElementDefaults", panel.Rows[2].LabelKey);
    }
}
