using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Rotula.App.Localization;

namespace Rotula.App.Help;

/// <summary>The F1 help: a list of topics on the left and the text of the chosen topic on the right.</summary>
internal sealed class HelpWindow : Window
{
    private static HelpWindow? _current;
    private readonly ListBox _list = new();
    private readonly FlowDocumentScrollViewer _viewer = new();
    private readonly IReadOnlyList<HelpTopic> _topics;

    private HelpWindow(string topicId)
    {
        _topics = HelpCatalog.For(Loc.Instance.LanguageCode);
        Title = Loc.Get("Help.WindowTitle");
        Width = 980;
        Height = 700;
        MinWidth = 640;
        MinHeight = 440;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        try { Icon = Views.BrandIcon.Source; } catch (Exception) { /* the help must work even without the icon */ }

        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        _list.Margin = new Thickness(8);
        _list.ItemsSource = _topics.Select(t => t.Title).ToList();
        _list.SelectionChanged += (_, _) => ShowSelected();
        Grid.SetColumn(_list, 0);
        root.Children.Add(_list);

        _viewer.Margin = new Thickness(8, 8, 8, 8);
        _viewer.IsToolBarVisible = false;
        _viewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        _viewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        Grid.SetColumn(_viewer, 1);
        root.Children.Add(_viewer);
        Content = root;
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };

        ShowTopic(topicId);
        Closed += (_, _) => { if (ReferenceEquals(_current, this)) _current = null; };
    }

    /// <summary>Opens help on the topic; a help window already open is brought forward and switched to the topic.</summary>
    public static void Open(Window owner, string? topicId)
    {
        if (_current is { IsLoaded: true })
        {
            _current.ShowTopic(topicId);
            _current.Activate();
            return;
        }
        var window = new HelpWindow(topicId ?? "overview");
        if (owner is { IsLoaded: true }) window.Owner = owner;
        _current = window;
        window.Show();
    }

    private void ShowTopic(string? id)
    {
        int index = 0;
        for (int i = 0; i < _topics.Count; i++)
            if (string.Equals(_topics[i].Id, id, StringComparison.Ordinal)) { index = i; break; }
        _list.SelectedIndex = index;
        if (_list.SelectedIndex == index) ShowSelected();
    }

    private void ShowSelected()
    {
        if (_list.SelectedIndex < 0 || _list.SelectedIndex >= _topics.Count) return;
        _viewer.Document = BuildDocument(_topics[_list.SelectedIndex].Body);
    }

    private static FlowDocument BuildDocument(string body)
    {
        var doc = new FlowDocument { FontSize = 14, PagePadding = new Thickness(12) };
        List? list = null;
        foreach (string raw in body.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            string line = raw.TrimEnd();
            if (line.Length == 0) { list = null; continue; }
            if (line.StartsWith("### ", StringComparison.Ordinal))
            {
                list = null;
                doc.Blocks.Add(MakeParagraph(line[4..], 15, true, new Thickness(0, 10, 0, 2)));
            }
            else if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                list = null;
                doc.Blocks.Add(MakeParagraph(line[3..], 18, true, new Thickness(0, 16, 0, 4)));
            }
            else if (line.StartsWith("# ", StringComparison.Ordinal))
            {
                list = null;
                doc.Blocks.Add(MakeParagraph(line[2..], 24, true, new Thickness(0, 0, 0, 10)));
            }
            else if (line.StartsWith("- ", StringComparison.Ordinal))
            {
                list ??= new List { Margin = new Thickness(0, 2, 0, 6) };
                if (!doc.Blocks.Contains(list)) doc.Blocks.Add(list);
                list.ListItems.Add(new ListItem(MakeParagraph(line[2..], 14, false, new Thickness(0, 1, 0, 1))));
            }
            else
            {
                list = null;
                bool numbered = char.IsDigit(line[0]) && line.Length > 2 && line[1] == '.' && line[2] == ' ';
                doc.Blocks.Add(MakeParagraph(line, 14, false, new Thickness(numbered ? 18 : 0, 2, 0, 4)));
            }
        }
        return doc;
    }

    /// <summary>A paragraph with **bold** spans (raw Markdown-like notation in the topic text).</summary>
    private static Paragraph MakeParagraph(string text, double size, bool bold, Thickness margin)
    {
        var p = new Paragraph { FontSize = size, Margin = margin };
        if (bold) p.FontWeight = FontWeights.Bold;
        int at = 0;
        while (at < text.Length)
        {
            int open = text.IndexOf("**", at, StringComparison.Ordinal);
            if (open < 0) { p.Inlines.Add(new Run(text[at..])); break; }
            if (open > at) p.Inlines.Add(new Run(text[at..open]));
            int close = text.IndexOf("**", open + 2, StringComparison.Ordinal);
            if (close < 0) { p.Inlines.Add(new Run(text[open..])); break; }
            p.Inlines.Add(new Run(text[(open + 2)..close]) { FontWeight = FontWeights.Bold });
            at = close + 2;
        }
        return p;
    }
}

/// <summary>F1 on any window: chooses the help topic from the selected object or the window type and opens the help.</summary>
internal static class HelpHook
{
    public static void Install() =>
        EventManager.RegisterClassHandler(typeof(Window), Keyboard.PreviewKeyDownEvent, new KeyEventHandler(OnPreviewKeyDown), true);

    private static void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.F1 || sender is HelpWindow) return;
        e.Handled = true;
        if (sender is Window window) HelpWindow.Open(window, TopicFor(window));
    }

    /// <summary>The topic for the window and its current work. Unknown windows get the overview.</summary>
    public static string TopicFor(Window window)
    {
        if (window is MainWindow main && main.DataContext is ViewModels.MainViewModel vm)
        {
            var selected = vm.Session.SelectedElements;
            if (selected.Count > 1) return "arrange";
            if (selected.Count == 1)
                return selected[0] switch
                {
                    Core.Elements.BarcodeElement => "barcodes",
                    Core.Elements.ImageElement => "images",
                    Core.Elements.TextElement => "text",
                    _ => "arrange",
                };
            return "overview";
        }
        return window.GetType().Name switch
        {
            "DataWindow" or "ConnectionManagerWindow" or "DatabaseSourceView" => "data",
            "PrintWindow" or "PreviewWindow" or "SheetLayoutWindow" => "printing",
            "ContentBuilderWindow" or "Gs1BuilderWindow" => "barcodes",
            "VariableDefaultsWindow" or "PromptDialogWindow" => "variables",
            "NewLabelWindow" => "label-setup",
            "StationWindow" or "StationSetupWindow" or "StationPinWindow" => "printing",
            _ => "overview",
        };
    }
}
