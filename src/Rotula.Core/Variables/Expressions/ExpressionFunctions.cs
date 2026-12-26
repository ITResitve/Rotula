using System.Globalization;
using System.Text;

namespace Rotula.Core.Variables.Expressions;

/// <summary>Description of one built-in function (used by the parser to check names and argument counts, and by documentation and user interfaces).</summary>
/// <param name="Name">Lower-case name.</param>
/// <param name="MinArgs">Fewest arguments.</param>
/// <param name="MaxArgs">Most arguments.</param>
/// <param name="Signature">Human-readable signature.</param>
/// <param name="Description">One-sentence description (English; the UI may show its own text).</param>
public sealed record ExpressionFunction(string Name, int MinArgs, int MaxArgs, string Signature, string Description);

/// <summary>The fixed list of functions an expression can call. Nothing else is reachable from an expression.</summary>
public static class ExpressionFunctions
{
    private const int Many = 32;

    /// <summary>All functions, in documentation order.</summary>
    public static IReadOnlyList<ExpressionFunction> All { get; } = new ExpressionFunction[]
    {
        new("concat", 1, Many, "concat(a, b, ...)", "Joins the texts one after the other. The same as a & b."),
        new("join", 2, Many, "join(separator, a, b, ...)", "Joins the texts with the separator between them, leaving out empty ones."),
        new("upper", 1, 1, "upper(text)", "Upper case."),
        new("lower", 1, 1, "lower(text)", "Lower case."),
        new("trim", 1, 1, "trim(text)", "Removes spaces at both ends."),
        new("length", 1, 1, "length(text)", "Number of characters."),
        new("left", 2, 2, "left(text, count)", "The first count characters."),
        new("right", 2, 2, "right(text, count)", "The last count characters."),
        new("substring", 2, 3, "substring(text, start, [length])", "Part of the text; start counts from 0."),
        new("padleft", 2, 3, "padleft(text, width, [character])", "Adds the character (default space) on the left until the text is width long."),
        new("padright", 2, 3, "padright(text, width, [character])", "Adds the character (default space) on the right until the text is width long."),
        new("replace", 3, 3, "replace(text, find, replacement)", "Replaces every occurrence of find (case sensitive)."),
        new("ifempty", 2, 2, "ifempty(text, fallback)", "The text, or the fallback when the text is empty."),
        new("coalesce", 2, Many, "coalesce(a, b, ...)", "The first one that is not empty."),
        new("number", 2, 3, "number(value, format, [culture])", "Writes a number with a .NET numeric format such as 0000.00 or N2."),
        new("date", 2, 3, "date(value, format, [culture])", "Rewrites a date given as yyyy-MM-dd or yyyyMMdd with a date preset or .NET pattern."),
        new("fixed", 2, 3, "fixed(value, decimals, [culture])", "Writes a number with exactly that many decimals (0-15) and no thousands separators."),
        new("money", 1, 2, "money(value, [culture])", "Writes a number as money with the currency symbol and decimals of the culture."),
        new("percent", 1, 3, "percent(value, [decimals], [culture])", "Writes a fraction as a percentage; decimals default to 2."),
        new("mask", 2, 3, "mask(text, pattern, [placeholder])", "Contents mask: every placeholder (default *) is replaced by the next character of the text; other characters stay."),
        new("repeat", 2, 2, "repeat(text, count)", "Repeats the text count times."),
        new("title", 1, 1, "title(text)", "Capitalises the first letter of every word, the rest lower case."),
        new("eancheck", 1, 1, "eancheck(value)", "GS1/EAN modulo-10 check digit (Luhn) of a string of digits; weights 3 and 1 from the right."),
        new("code39check", 1, 1, "code39check(text)", "Code 39 modulo-43 check character of uppercase letters, digits and - . $ / + %."),
        new("lookup", 2, 3, "lookup(key, pairs, [fallback])", "Looks the key up in pairs separated by ; or a new line (name=value); returns the value, else the fallback or an empty text."),
        new("allergens", 2, 3, "allergens(text, allergens, [exceptions])", "Highlights food allergens in an ingredient list by writing them in capitals; allergens and exceptions are lists separated by semicolons."),
        new("allergensbold", 2, 3, "allergensbold(text, allergens, [exceptions])", "Marks food allergens in an ingredient list as <b>bold</b> with the rich-text markup; use it in a text with a Windows font."),
    };

    private static readonly Dictionary<string, ExpressionFunction> ByName = All.ToDictionary(f => f.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>Finds a function by name (not case sensitive), or null.</summary>
    public static ExpressionFunction? Find(string name) => ByName.GetValueOrDefault(name);
}

/// <summary>Evaluates a <see cref="ParsedExpression"/> against variable values.</summary>
public static class ExpressionEvaluator
{
    /// <summary>
    /// Evaluates the expression. Values are looked up with <paramref name="lookup"/> (null = the variable does not exist). The first error stops
    /// evaluation and is returned in <paramref name="error"/>; the result is then an empty string. When <paramref name="warnings"/> is given, a
    /// variable that does not exist is not an error: it counts as empty text and a warning is added to the list (the same leniency as a missing
    /// <c>{{placeholder}}</c> on a label).
    /// </summary>
    public static string Evaluate(ParsedExpression expression, Func<string, string?> lookup, out ExpressionError? error, List<ExpressionError>? warnings = null)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(lookup);
        try
        {
            error = null;
            return Eval(expression.Root, lookup, warnings);
        }
        catch (ExpressionParser.ExpressionException ex)
        {
            error = ex.Error;
            return string.Empty;
        }
    }

    private static ExpressionParser.ExpressionException Fail(string key, int position, params string[] args) => new(new ExpressionError(key, position, args));

    private static string Eval(ExpressionNode node, Func<string, string?> lookup, List<ExpressionError>? warnings)
    {
        switch (node)
        {
            case LiteralNode l:
                return l.Value;
            case VariableNode v:
            {
                string? value = lookup(v.Name);
                if (value is not null) return value;
                if (warnings is null) throw Fail(VariableMessageKeys.ExpressionUnknownVariable, v.Position, v.Name);
                warnings.Add(new ExpressionError(VariableMessageKeys.ExpressionUnknownVariable, v.Position, new[] { v.Name }));
                return string.Empty;
            }
            case CallNode c:
            {
                var args = new string[c.Arguments.Count];
                for (int i = 0; i < args.Length; i++) args[i] = Eval(c.Arguments[i], lookup, warnings);
                string result = Call(c, args);
                if (result.Length > VariableLimits.MaxValueLength)
                    throw Fail(VariableMessageKeys.ExpressionResultTooLong, c.Position, VariableLimits.MaxValueLength.ToString(CultureInfo.InvariantCulture));
                return result;
            }
            default:
                throw new InvalidOperationException("Unknown expression node.");
        }
    }

    private static string Call(CallNode c, string[] a)
    {
        string fn = c.Function;
        switch (fn)
        {
            case "concat":
            {
                long total = 0;
                foreach (var s in a) total += s.Length;
                if (total > VariableLimits.MaxValueLength) throw TooLong(c);
                return string.Concat(a);
            }
            case "join":
            {
                var parts = a.Skip(1).Where(s => s.Length > 0).ToList();
                long total = parts.Sum(s => (long)s.Length) + (long)Math.Max(0, parts.Count - 1) * a[0].Length;
                if (total > VariableLimits.MaxValueLength) throw TooLong(c);
                return string.Join(a[0], parts);
            }
            case "upper": return a[0].ToUpperInvariant();
            case "lower": return a[0].ToLowerInvariant();
            case "trim": return a[0].Trim();
            case "length": return a[0].Length.ToString(CultureInfo.InvariantCulture);
            case "left": { int n = Count(c, a, 1); return a[0][..Math.Min(n, a[0].Length)]; }
            case "right": { int n = Count(c, a, 1); return a[0][Math.Max(0, a[0].Length - n)..]; }
            case "substring":
            {
                int start = Count(c, a, 1);
                if (start >= a[0].Length) return string.Empty;
                int len = a.Length > 2 ? Count(c, a, 2) : a[0].Length - start;
                return a[0].Substring(start, Math.Min(len, a[0].Length - start));
            }
            case "padleft":
            case "padright":
            {
                int width = Count(c, a, 1);
                if (width > VariableLimits.MaxValueLength) throw TooLong(c);
                char pad = ' ';
                if (a.Length > 2)
                {
                    if (a[2].Length != 1) throw Fail(VariableMessageKeys.ExpressionBadArgument, c.Position, fn, "3");
                    pad = a[2][0];
                }
                return fn == "padleft" ? a[0].PadLeft(width, pad) : a[0].PadRight(width, pad);
            }
            case "replace":
            {
                if (a[1].Length == 0) throw Fail(VariableMessageKeys.ExpressionBadArgument, c.Position, fn, "2");
                // Count first: a short search text with a long replacement could otherwise build a huge string before any limit is checked.
                int hits = 0;
                for (int i = a[0].IndexOf(a[1], StringComparison.Ordinal); i >= 0; i = a[0].IndexOf(a[1], i + a[1].Length, StringComparison.Ordinal)) hits++;
                long size = a[0].Length + (long)hits * (a[2].Length - a[1].Length);
                if (size > VariableLimits.MaxValueLength) throw TooLong(c);
                return a[0].Replace(a[1], a[2], StringComparison.Ordinal);
            }
            case "ifempty": return a[0].Length > 0 ? a[0] : a[1];
            case "coalesce": return a.FirstOrDefault(s => s.Length > 0) ?? string.Empty;
            case "number": return FormatNumber(c, a);
            case "date": return FormatDate(c, a);
            case "fixed": return FormatFixed(c, a);
            case "money": return FormatMoney(c, a);
            case "percent": return FormatPercent(c, a);
            case "mask": return FormatMask(c, a);
            case "repeat": return Repeat(c, a);
            case "title": return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(a[0].ToLowerInvariant());
            case "eancheck": return Mod10(c, a);
            case "code39check": return Mod43(c, a);
            case "lookup": return Lookup(a);
            case "allergens": return HighlightAllergens(a);
            case "allergensbold": return HighlightAllergens(a, boldMarkup: true);
            default:
                throw new InvalidOperationException("Function without implementation: " + fn);
        }
    }

    private static ExpressionParser.ExpressionException TooLong(CallNode c) =>
        Fail(VariableMessageKeys.ExpressionResultTooLong, c.Position, VariableLimits.MaxValueLength.ToString(CultureInfo.InvariantCulture));

    private static int Count(CallNode c, string[] a, int index)
    {
        if (!int.TryParse(a[index].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int n) || n < 0)
            throw Fail(VariableMessageKeys.ExpressionBadArgument, c.Position, c.Function, (index + 1).ToString(CultureInfo.InvariantCulture));
        return n;
    }

    private static CultureInfo CultureArg(CallNode c, string[] a, int index)
    {
        if (a.Length <= index || a[index].Length == 0) return CultureInfo.InvariantCulture;
        try { return CultureInfo.GetCultureInfo(a[index], predefinedOnly: true); }
        catch (CultureNotFoundException) { throw Fail(VariableMessageKeys.ExpressionBadArgument, c.Position, c.Function, (index + 1).ToString(CultureInfo.InvariantCulture)); }
    }

    private static string FormatNumber(CallNode c, string[] a)
    {
        if (!decimal.TryParse(a[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal value))
            throw Fail(VariableMessageKeys.ExpressionNotNumber, c.Position, c.Function, Clip(a[0]));
        if (a[1].Length == 0 || a[1].Length > 32) throw Fail(VariableMessageKeys.ExpressionBadFormat, c.Position, c.Function, Clip(a[1]));
        var culture = CultureArg(c, a, 2);
        try { return value.ToString(a[1], culture); }
        catch (FormatException) { throw Fail(VariableMessageKeys.ExpressionBadFormat, c.Position, c.Function, Clip(a[1])); }
    }

    private static decimal NumberArg(CallNode c, string text)
    {
        if (!decimal.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal value))
            throw Fail(VariableMessageKeys.ExpressionNotNumber, c.Position, c.Function, Clip(text));
        return value;
    }

    private static string FormatFixed(CallNode c, string[] a)
    {
        decimal value = NumberArg(c, a[0]);
        int decimals = Count(c, a, 1);
        if (decimals > 15) throw Fail(VariableMessageKeys.ExpressionBadArgument, c.Position, c.Function, "2");
        return value.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureArg(c, a, 2));
    }

    private static string FormatMoney(CallNode c, string[] a) => NumberArg(c, a[0]).ToString("C", CultureArg(c, a, 1));

    private static string FormatPercent(CallNode c, string[] a)
    {
        decimal value = NumberArg(c, a[0]);
        int decimals = 2;
        if (a.Length > 1 && a[1].Trim().Length > 0)
        {
            decimals = Count(c, a, 1);
            if (decimals > 15) throw Fail(VariableMessageKeys.ExpressionBadArgument, c.Position, c.Function, "2");
        }
        return value.ToString("P" + decimals.ToString(CultureInfo.InvariantCulture), CultureArg(c, a, 2));
    }

    /// <summary>
    /// Contents mask: every placeholder character in the pattern takes the next character of the text, all other pattern
    /// characters stay as they are. A placeholder with no text left draws nothing; text beyond the last placeholder is
    /// added at the end so no data is lost. mask('AD951', '**C - ** /*/') gives 'ADC - 95 /1/'.
    /// </summary>
    private static string FormatMask(CallNode c, string[] a)
    {
        string text = a[0], pattern = a[1];
        char mark = a.Length > 2 && a[2].Length > 0 ? a[2][0] : '*';
        var sb = new StringBuilder(pattern.Length + text.Length);
        int at = 0;
        foreach (char p in pattern)
        {
            if (p == mark)
            {
                if (at < text.Length) sb.Append(text[at++]);
            }
            else sb.Append(p);
            if (sb.Length > VariableLimits.MaxValueLength) throw TooLong(c);
        }
        if (at < text.Length) sb.Append(text, at, text.Length - at);
        if (sb.Length > VariableLimits.MaxValueLength) throw TooLong(c);
        return sb.ToString();
    }

    /// <summary>
    /// Emphasises allergens in an ingredient list the way EU regulation 1169/2011 allows: the allergen words are written
    /// in capitals while the rest of the list stays as it is. Words match whole (so "milk" does not hit "milkfat") and are
    /// case insensitive. Exceptions (for example "coconut milk") protect their words from being highlighted.
    /// </summary>
    private static string HighlightAllergens(string[] a, bool boldMarkup = false)
    {
        string text = a[0];
        var allergens = SplitList(a[1]);
        var exceptions = a.Length > 2 ? SplitList(a[2]) : new List<string>();
        if (text.Length == 0 || allergens.Count == 0) return text;
        var skip = new bool[text.Length];
        foreach (string exception in exceptions)
            foreach (var (start, length) in Occurrences(text, exception))
                for (int i = start; i < start + length; i++) skip[i] = true;
        var mark = new bool[text.Length];
        foreach (string allergen in allergens)
            foreach (var (start, length) in Occurrences(text, allergen))
            {
                bool protectedByException = false;
                for (int i = start; i < start + length; i++) protectedByException |= skip[i];
                if (protectedByException) continue;
                for (int i = start; i < start + length; i++) mark[i] = true;
            }
        if (boldMarkup)
        {
            var marked = new StringBuilder(text.Length + 16);
            for (int i = 0; i < text.Length; i++)
            {
                if (mark[i] && (i == 0 || !mark[i - 1])) marked.Append("<b>");
                marked.Append(text[i]);
                if (mark[i] && (i == text.Length - 1 || !mark[i + 1])) marked.Append("</b>");
            }
            return marked.ToString();
        }
        var chars = text.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (mark[i]) chars[i] = char.ToUpperInvariant(chars[i]);
        return new string(chars);
    }

    private static List<string> SplitList(string raw) => raw.Split([';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
        .Select(s => s.Trim()).Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    private static IEnumerable<(int Start, int Length)> Occurrences(string text, string phrase)
    {
        phrase = phrase.Trim();
        if (phrase.Length == 0) yield break;
        int at = 0;
        while (at <= text.Length - phrase.Length && (at = text.IndexOf(phrase, at, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            int end = at + phrase.Length;
            if ((at == 0 || !char.IsLetterOrDigit(text[at - 1])) && (end == text.Length || !char.IsLetterOrDigit(text[end])))
                yield return (at, phrase.Length);
            at++;
        }
    }

    private static string Mod10(CallNode c, string[] a)
    {
        string digits = a[0].Trim();
        if (digits.Length == 0) throw Fail(VariableMessageKeys.ExpressionNotNumber, c.Position, c.Function, Clip(a[0]));
        int sum = 0, weight = 3;
        for (int i = digits.Length - 1; i >= 0; i--)
        {
            char ch = digits[i];
            if (ch is < '0' or > '9') throw Fail(VariableMessageKeys.ExpressionNotNumber, c.Position, c.Function, Clip(a[0]));
            sum += (ch - '0') * weight;
            weight = weight == 3 ? 1 : 3;
        }
        return ((10 - sum % 10) % 10).ToString(CultureInfo.InvariantCulture);
    }

    private static string Mod43(CallNode c, string[] a)
    {
        const string alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%";
        string text = a[0].ToUpperInvariant();
        int sum = 0;
        for (int i = 0; i < text.Length; i++)
        {
            int v = alphabet.IndexOf(text[i]);
            if (v < 0) throw Fail(VariableMessageKeys.ExpressionBadArgument, c.Position, c.Function, "1");
            sum += v * (i + 1);
        }
        return alphabet[sum % 43].ToString();
    }

    private static string Lookup(string[] a)
    {
        string key = a[0].Trim();
        foreach (string line in a[1].Split([';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = line.IndexOf('=');
            if (eq <= 0) continue;
            if (string.Equals(line[..eq].Trim(), key, StringComparison.OrdinalIgnoreCase)) return line[(eq + 1)..].Trim();
        }
        return a.Length > 2 ? a[2] : string.Empty;
    }

    private static string Repeat(CallNode c, string[] a)
    {
        int count = Count(c, a, 1);
        if ((long)a[0].Length * count > VariableLimits.MaxValueLength) throw TooLong(c);
        return string.Concat(Enumerable.Repeat(a[0], count));
    }

    private static string FormatDate(CallNode c, string[] a)
    {
        string text = a[0].Trim();
        if (!DateTime.TryParseExact(text, DateInputFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw Fail(VariableMessageKeys.ExpressionNotDate, c.Position, c.Function, Clip(a[0]));
        var culture = CultureArg(c, a, 2);
        string? formatted = DateFormats.TryFormat(date, a[1], culture);
        return formatted ?? throw Fail(VariableMessageKeys.ExpressionBadFormat, c.Position, c.Function, Clip(a[1]));
    }

    /// <summary>The input shapes the <c>date</c> function reads.</summary>
    internal static readonly string[] DateInputFormats = { "yyyy-MM-dd", "yyyyMMdd", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd'T'HH:mm" };

    private static string Clip(string s) => s.Length > 40 ? s[..40] : s;
}
