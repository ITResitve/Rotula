using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Rotula.App.Localization;
using Rotula.Core.Model;
using Rotula.Core.Variables;

namespace Rotula.App.ViewModels;

/// <summary>One variable in the "Default values" dialog or under an element's content: its name, kind and the value it uses when nothing else supplies one.</summary>
public sealed partial class VariableDefaultRow : ObservableObject
{
    private readonly Action<string>? _changed;
    private bool _silent;

    /// <summary>Creates a row.</summary>
    /// <param name="name">Variable name, as written in <c>{{name}}</c>.</param>
    /// <param name="kind">What produces the value (text, date, counter, prompt, computed).</param>
    /// <param name="value">The current default (the sample value).</param>
    /// <param name="changed">Called with the new text while the user types (the inline boxes apply at once); null for a dialog that applies on OK.</param>
    public VariableDefaultRow(string name, VariableKind kind, string value, Action<string>? changed = null)
    {
        Name = name;
        Kind = kind;
        _value = value;
        _changed = changed;
    }

    /// <summary>Variable name, as written in <c>{{name}}</c>.</summary>
    public string Name { get; }

    /// <summary>What produces the value.</summary>
    public VariableKind Kind { get; private set; }

    /// <summary>Translated name of the kind, shown under the variable name.</summary>
    public string KindText => Loc.EnumName(Kind);

    /// <summary>Tool tip of the box, naming the variable.</summary>
    public string Hint => Loc.Get("VarDefaults.Value.Hint", Name);

    /// <summary>The default value, edited by the user.</summary>
    [ObservableProperty]
    private string _value;

    partial void OnValueChanged(string value)
    {
        if (!_silent) _changed?.Invoke(value);
    }

    /// <summary>Shows a value that came from the document without counting it as an edit (no callback, no loop).</summary>
    public void SetValueSilently(string value)
    {
        if (Value == value) return;
        _silent = true;
        try { Value = value; }
        finally { _silent = false; }
    }

    /// <summary>Updates the kind shown under the name (a variable can be given a definition elsewhere).</summary>
    public void SetKindSilently(VariableKind kind)
    {
        if (Kind == kind) return;
        Kind = kind;
        OnPropertyChanged(nameof(Kind));
        OnPropertyChanged(nameof(KindText));
    }

    /// <summary>Re-reads the translated texts after a language change.</summary>
    public void RefreshLanguage()
    {
        OnPropertyChanged(nameof(KindText));
        OnPropertyChanged(nameof(Hint));
    }
}

/// <summary>
/// The "Default values" dialog: one box per variable of the label. A default fills the label on screen until real data arrives and is the value the
/// Print dialog offers the operator, so a template or a label with questions shows a complete example instead of empty fields.
/// </summary>
public sealed class VariableDefaultsViewModel
{
    private readonly List<VariableDefaultRow> _rows;

    /// <summary>Creates the dialog for the variables of a label, in label order.</summary>
    /// <param name="variables">The variables to show.</param>
    public VariableDefaultsViewModel(IEnumerable<LabelVariable> variables)
    {
        ArgumentNullException.ThrowIfNull(variables);
        _rows = variables.Select(v => new VariableDefaultRow(v.Name, v.Kind, v.SampleValue)).ToList();
        Rows = new ObservableCollection<VariableDefaultRow>(_rows);
    }

    /// <summary>The rows, one per variable.</summary>
    public ObservableCollection<VariableDefaultRow> Rows { get; }

    /// <summary>True when the user pressed OK; the caller then stores <see cref="Values"/>.</summary>
    public bool Accepted { get; private set; }

    /// <summary>The edited values by variable name, in label order.</summary>
    public IReadOnlyList<(string Name, string Value)> Values => _rows.Select(r => (r.Name, r.Value ?? string.Empty)).ToList();

    /// <summary>True when nothing is listed (a caller can then skip the dialog).</summary>
    public bool IsEmpty => _rows.Count == 0;

    /// <summary>Marks the dialog as accepted.</summary>
    public void Accept() => Accepted = true;

    /// <summary>Re-reads the translated texts of the rows after a language change.</summary>
    public void RefreshLanguage()
    {
        foreach (var row in _rows) row.RefreshLanguage();
    }
}
