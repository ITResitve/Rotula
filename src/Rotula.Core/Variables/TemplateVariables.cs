using System.Text.RegularExpressions;
using Rotula.Core.Elements;
using Rotula.Core.Model;
using Rotula.Core.Zpl;

namespace Rotula.Core.Variables;

/// <summary>
/// The <c>{{name}}</c> placeholders of a design as declared variables, so a ZPL file written as a template (the placeholders stay in the file)
/// keeps working when it is opened again: every name that no variable declares becomes a prompt, which the Print dialog asks the operator for and
/// which the data merge can fill from a column of the same name.
/// </summary>
/// <remarks>
/// <para>
/// ZPL cannot express a placeholder, so a plain import turns <c>{{name}}</c> into text. With the "ZPL template" option switched on, the importer
/// calls <see cref="Declare"/> afterwards, and <see cref="ZplGenerator.GenerateTemplate"/> writes the placeholders back out instead of the values.
/// Only text and barcode content is read; raw ZPL kept from a command Rotula does not model is never interpreted.
/// </para>
/// <para>
/// A template can also carry default values, written as <c>{{name=value}}</c> — usually in a block of comments at the top of the file, where a
/// printer ignores them and every other system can read them (<c>^FX {{SIF_ARTIKEL=105616}}</c>). <see cref="Declare"/> reads those lines and gives
/// the variable the value as its sample, so the label shows a complete example before anything is typed and the Print dialog offers the value to
/// the operator. The default is written to the file only as that comment; the printed label still uses the placeholder.
/// </para>
/// </remarks>
public static class TemplateVariables
{
    // {{name=value}}: the name is the one a placeholder accepts; the value runs to the closing braces and may hold spaces. Braces and line
    // breaks end it, so a comment line cannot swallow the rest of the file.
    private static readonly Regex DefaultToken = new(@"\{\{\s*#?([A-Za-z_][A-Za-z0-9_]*)\s*=\s*([^{}\r\n]*?)\s*\}\}",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// The distinct placeholder names of <paramref name="doc"/>, in order of appearance (case-insensitive). A leading <c>#</c> (a counter column,
    /// <c>{{#Name}}</c>) is not a declared variable and is left out.
    /// </summary>
    public static IReadOnlyList<string> NamesIn(LabelDocument doc)
    {
        ArgumentNullException.ThrowIfNull(doc);
        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var element in doc.Elements)
        {
            if (TemplateText(element) is not { } template || template.IndexOf("{{", StringComparison.Ordinal) < 0) continue;
            foreach (var name in VariableResolver.FindVariables(template))
                if (!name.StartsWith('#')) seen.Add(name);
        }
        names.AddRange(seen);
        return names;
    }

    /// <summary>
    /// The default values the design carries as <c>{{name=value}}</c> (a comment line usually), by name (case-insensitive). A name that appears
    /// more than once keeps its first value.
    /// </summary>
    public static IReadOnlyDictionary<string, string> DefaultsIn(LabelDocument doc)
    {
        ArgumentNullException.ThrowIfNull(doc);
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var element in doc.Elements)
        {
            string? text = element switch
            {
                // The text as written: a numbered field's template is its generated {{Field1}}, which no default line can match.
                TextElement t => t.Text,
                BarcodeElement b => b.Data,
                RawZplElement r => r.Zpl,
                _ => null,
            };
            if (text is null || text.IndexOf("{{", StringComparison.Ordinal) < 0) continue;
            foreach (Match m in DefaultToken.Matches(text))
            {
                string value = m.Groups[2].Value;
                if (value.Length > VariableLimits.MaxValueLength) value = value[..VariableLimits.MaxValueLength];
                values.TryAdd(m.Groups[1].Value, value);
            }
        }
        return values;
    }

    /// <summary>True when <see cref="Declare"/> would add a variable or change a prompt's default value, so a caller can avoid an empty undo step.</summary>
    public static bool HasPendingWork(LabelDocument doc)
    {
        ArgumentNullException.ThrowIfNull(doc);
        var declared = new HashSet<string>(doc.Variables.Select(v => v.Name ?? string.Empty), StringComparer.OrdinalIgnoreCase);
        if (NamesIn(doc).Any(n => !declared.Contains(n))) return true;
        foreach (var (name, value) in DefaultsIn(doc))
        {
            var variable = doc.Variables.FirstOrDefault(v => v.Kind == VariableKind.Prompt && string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase));
            if (variable is not null && variable.SampleValue != value) return true;
        }
        return false;
    }

    /// <summary>
    /// Declares a <see cref="VariableKind.Prompt"/> variable for every placeholder of <paramref name="doc"/> that no variable declares yet, gives
    /// the prompt variables their default values (<c>{{name=value}}</c>, see <see cref="DefaultsIn"/>) and returns how many variables were added.
    /// The prompt asks for the value with the variable name (underscores read as spaces) and remembers the last answer, so a template is printed by
    /// typing the values once. The label gets an id if it had none, because that is what the remembered answers are kept under.
    /// </summary>
    public static int Declare(LabelDocument doc)
    {
        ArgumentNullException.ThrowIfNull(doc);
        var declared = new HashSet<string>(doc.Variables.Select(v => v.Name ?? string.Empty), StringComparer.OrdinalIgnoreCase);
        int added = 0;
        foreach (var name in NamesIn(doc))
        {
            if (!declared.Add(name)) continue;
            doc.Variables.Add(Create(name));
            added++;
        }
        ApplyDefaults(doc);
        if (added > 0) doc.EnsureId();
        return added;
    }

    /// <summary>
    /// Gives every declared prompt variable the value its <c>{{name=value}}</c> line carries and returns how many variables changed. A variable
    /// that already holds a different value is overwritten: the file is the source of the default. Variables of other kinds (a numbered field's
    /// plain variable, a counter, a date) are left alone.
    /// </summary>
    public static int ApplyDefaults(LabelDocument doc)
    {
        ArgumentNullException.ThrowIfNull(doc);
        var defaults = DefaultsIn(doc);
        if (defaults.Count == 0) return 0;
        int changed = 0;
        foreach (var variable in doc.Variables)
        {
            if (variable.Kind != VariableKind.Prompt || !defaults.TryGetValue(variable.Name, out var value)) continue;
            if (variable.SampleValue == value) continue;
            variable.SampleValue = value;
            changed++;
        }
        return changed;
    }

    /// <summary>A prompt variable for a template placeholder: the question is the name, the last answer is remembered.</summary>
    public static LabelVariable Create(string name) => new(name)
    {
        Kind = VariableKind.Prompt,
        Prompt = new PromptVariableOptions { Label = name.Replace('_', ' '), RememberLast = true },
    };

    /// <summary>The text that can hold placeholders: a text or barcode template; a numbered field counts through its placeholder.</summary>
    private static string? TemplateText(LabelElement element) => element switch
    {
        TextElement t => t.GetTemplate(),
        BarcodeElement b => b.Data,
        _ => null,
    };
}
