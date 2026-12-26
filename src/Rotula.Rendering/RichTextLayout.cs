using Rotula.Core.Text;
using Rotula.Rendering.Input;
using SkiaSharp;

namespace Rotula.Rendering;

/// <summary>One piece of text with the same look, produced by parsing the simple rich-text markup.</summary>
internal sealed record RichRun(string Text, bool Bold, bool Italic, bool Underline);

/// <summary>
/// The tiny markup language of a Windows-font text: &lt;b&gt;, &lt;i&gt; and &lt;u&gt; switch bold, italic and underline
/// on until their closing tag. Any other text, including unknown tags, stays exactly as it is.
/// </summary>
internal static class RichTextMarkup
{
    public static bool Contains(string? text) =>
        text is not null && (text.Contains("<b>", StringComparison.OrdinalIgnoreCase) || text.Contains("</b>", StringComparison.OrdinalIgnoreCase)
            || text.Contains("<i>", StringComparison.OrdinalIgnoreCase) || text.Contains("</i>", StringComparison.OrdinalIgnoreCase)
            || text.Contains("<u>", StringComparison.OrdinalIgnoreCase) || text.Contains("</u>", StringComparison.OrdinalIgnoreCase));

    /// <summary>Splits <paramref name="text"/> into styled runs. Unknown or malformed tags remain literal characters.</summary>
    public static List<RichRun> Parse(string text)
    {
        var runs = new List<RichRun>();
        var current = new System.Text.StringBuilder();
        bool bold = false, italic = false, underline = false;
        void Flush()
        {
            if (current.Length == 0) return;
            runs.Add(new RichRun(current.ToString(), bold, italic, underline));
            current.Clear();
        }
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '<' && TryTag(text, i, out string name, out bool closing, out int length))
            {
                Flush();
                switch (name)
                {
                    case "b": bold = !closing; break;
                    case "i": italic = !closing; break;
                    case "u": underline = !closing; break;
                }
                i += length - 1;
            }
            else current.Append(text[i]);
        }
        Flush();
        if (runs.Count == 0) runs.Add(new RichRun(string.Empty, false, false, false));
        return runs;
    }

    private static bool TryTag(string text, int at, out string name, out bool closing, out int length)
    {
        name = string.Empty; closing = false; length = 0;
        int p = at + 1;
        if (p < text.Length && text[p] == '/') { closing = true; p++; }
        if (p >= text.Length) return false;
        char c = char.ToLowerInvariant(text[p]);
        if (c is not ('b' or 'i' or 'u')) return false;
        p++;
        if (p >= text.Length || text[p] != '>') return false;
        name = c.ToString(); length = p - at + 1;
        return true;
    }
}

/// <summary>What the preview and the rasteriser need from a laid-out text, whether plain or rich.</summary>
internal interface ITextLayout : IDisposable
{
    double Width { get; }
    double Height { get; }
    float Ascent { get; }
    TextOverflow Overflow { get; }
    int LineCount { get; }
    void Paint(SKCanvas canvas, SKPaint paint);
}

/// <summary>
/// Lays out and paints a Windows-font text whose runs have different bold, italic and underline styles. It is the rich-text
/// counterpart of <see cref="TextBlockLayout"/> and is used by both the preview and the rasteriser, so they agree.
/// </summary>
internal sealed class RichTextLayout : ITextLayout
{
    private sealed record Piece(string Text, bool Bold, bool Italic, bool Underline, float Width);
    private sealed class Word
    {
        public List<Piece> Pieces { get; } = new();
        public float Width;
    }
    private sealed class Line
    {
        public List<Word> Words { get; } = new();
        public float Width;
    }

    private readonly string _family;
    private readonly bool _baseBold, _baseItalic, _baseUnderline;
    private readonly float _em;
    private readonly Dictionary<(bool Bold, bool Italic), SKFont> _fonts = new();
    private readonly float _space;
    private readonly bool _boxWidthSet;
    private readonly double _boxWidth;
    private readonly RenderTextAlignment _alignment;
    private readonly float _hanging;
    private readonly List<Line> _lines = new();

    public RichTextLayout(string text, string familyName, bool baseBold, bool baseItalic, float em, bool underline, double boxWidth, double boxHeight,
        int maxLines, double lineSpacing, RenderTextAlignment alignment, double hangingIndent)
    {
        _family = familyName; _baseBold = baseBold; _baseItalic = baseItalic; _baseUnderline = underline; _em = em;
        _boxWidthSet = boxWidth > 0; _boxWidth = boxWidth; _alignment = alignment; _hanging = (float)Math.Max(0, hangingIndent);
        var baseFont = FontFor(false, false);
        LineHeight = baseFont.Spacing + (float)lineSpacing;
        Ascent = -baseFont.Metrics.Ascent;
        _space = baseFont.MeasureText(" ");

        // Paragraphs are first turned into words; a word may consist of several styled pieces.
        var paragraphs = new List<List<Word>> { new() };
        Word? word = null;
        void EndWord()
        {
            if (word is null) return;
            paragraphs[^1].Add(word);
            word = null;
        }
        foreach (var run in RichTextMarkup.Parse(text))
        {
            foreach (char ch in run.Text)
            {
                if (ch == '\n')
                {
                    EndWord();
                    paragraphs.Add(new List<Word>());
                }
                else if (ch == '\r') { }
                else if (ch is ' ' or '\t')
                {
                    EndWord();
                }
                else
                {
                    word ??= new Word();
                    var font = FontFor(run.Bold, run.Italic);
                    var last = word.Pieces.Count > 0 ? word.Pieces[^1] : null;
                    if (last is not null && last.Bold == run.Bold && last.Italic == run.Italic && last.Underline == run.Underline)
                        word.Pieces[^1] = last with { Text = last.Text + ch };
                    else
                        word.Pieces.Add(new Piece(ch.ToString(), run.Bold, run.Italic, run.Underline, 0));
                }
            }
        }
        EndWord();

        // Measure every word with the font of each of its pieces.
        foreach (var paragraph in paragraphs)
            foreach (var w in paragraph)
            {
                float width = 0;
                for (int i = 0; i < w.Pieces.Count; i++)
                {
                    var p = w.Pieces[i];
                    var font = FontFor(p.Bold, p.Italic);
                    float pw = font.MeasureText(p.Text);
                    w.Pieces[i] = p with { Width = pw };
                    width += pw;
                }
                w.Width = width;
            }

        double Room() => _lines.Count == 0 ? _boxWidth : Math.Max(1, _boxWidth - _hanging);
        foreach (var paragraph in paragraphs)
        {
            double full = paragraph.Sum(w => (double)w.Width) + _space * Math.Max(0, paragraph.Count - 1);
            if (!_boxWidthSet || full <= Room())
            {
                var one = new Line { Width = (float)full };
                one.Words.AddRange(paragraph);
                _lines.Add(one);
                continue;
            }
            var current = new Line();
            foreach (var w in paragraph)
            {
                double addition = current.Words.Count == 0 ? w.Width : _space + w.Width;
                if (current.Words.Count > 0 && current.Width + addition > Room())
                {
                    _lines.Add(current);
                    current = new Line();
                    addition = w.Width;
                }
                current.Words.Add(w);
                current.Width += (float)addition;
            }
            _lines.Add(current);
        }

        int allowed = maxLines;
        int fitByHeight = 0;
        if (boxHeight > 0 && LineHeight > 0)
        {
            fitByHeight = Math.Max(1, (int)Math.Floor(boxHeight / LineHeight));
            allowed = allowed > 0 ? Math.Min(allowed, fitByHeight) : fitByHeight;
        }
        int total = _lines.Count;
        if (maxLines > 0 && total > maxLines) Overflow |= TextOverflow.Lines;
        if (fitByHeight > 0 && total > fitByHeight) Overflow |= TextOverflow.Height;
        if (allowed > 0 && _lines.Count > allowed) _lines.RemoveRange(allowed, _lines.Count - allowed);
        if (_boxWidthSet)
            for (int i = 0; i < _lines.Count; i++)
                if (_lines[i].Width > AvailableWidth(i) + 0.5) { Overflow |= TextOverflow.Width; break; }

        Width = _boxWidthSet ? _boxWidth : (_lines.Count == 0 ? 0 : _lines.Max(l => (double)l.Width));
        Height = LineHeight * _lines.Count;
    }

    public float LineHeight { get; }
    public float Ascent { get; }
    public double Width { get; }
    public double Height { get; }
    public TextOverflow Overflow { get; }
    public int LineCount => _lines.Count;

    private double AvailableWidth(int line) => line == 0 ? _boxWidth : Math.Max(1, _boxWidth - _hanging);

    private SKFont FontFor(bool bold, bool italic)
    {
        bool b = _baseBold || bold, i = _baseItalic || italic;
        if (_fonts.TryGetValue((b, i), out var font)) return font;
        var resolved = TypefaceSource.Resolve(_family, b, i);
        font = new SKFont(resolved.Typeface, _em) { Edging = SKFontEdging.Antialias, Subpixel = true, SkewX = resolved.SkewX };
        _fonts[(b, i)] = font;
        return font;
    }

    public void Paint(SKCanvas canvas, SKPaint paint)
    {
        for (int n = 0; n < _lines.Count; n++)
        {
            var line = _lines[n];
            float indent = n == 0 ? 0f : _hanging;
            float room = (float)Width - indent;
            float x = indent;
            if (_boxWidthSet)
                x += _alignment switch
                {
                    RenderTextAlignment.Center => (room - line.Width) / 2f,
                    RenderTextAlignment.Right => room - line.Width,
                    _ => 0f,
                };
            float baseline = Ascent + n * LineHeight;
            foreach (var word in line.Words)
            {
                foreach (var piece in word.Pieces)
                {
                    var font = FontFor(piece.Bold, piece.Italic);
                    canvas.DrawText(piece.Text, x, baseline, SKTextAlign.Left, font, paint);
                    if (_baseUnderline || piece.Underline) DrawUnderline(canvas, x, baseline, piece.Width, font, paint);
                    x += piece.Width;
                }
                x += _space;
            }
        }
    }

    private static void DrawUnderline(SKCanvas canvas, float x, float baseline, float width, SKFont font, SKPaint paint)
    {
        var m = font.Metrics;
        float thickness = Math.Max(1f, m.UnderlineThickness ?? font.Size / 14f);
        float top = baseline + (m.UnderlinePosition ?? font.Size / 10f);
        canvas.DrawRect(x, top, width, thickness, paint);
    }

    public void Dispose()
    {
        foreach (var font in _fonts.Values) font.Dispose();
        _fonts.Clear();
    }
}
