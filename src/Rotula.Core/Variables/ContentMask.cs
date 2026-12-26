using System.Text;

namespace Rotula.Core.Variables;

/// <summary>
/// A contents mask reformats a printed value without changing the stored data: every <c>*</c> in the mask takes the next
/// character of the value and every other character is written as it is. <c>**C - ** /*/</c> turns <c>AD951</c> into
/// <c>ADC - 95 /1/</c>. Placeholders left without data draw nothing; text after the last placeholder is added at the end.
/// </summary>
public static class ContentMask
{
    /// <summary>Longest mask a label may store.</summary>
    public const int MaxLength = 200;

    /// <summary>The character in the mask that stands for the next character of the value.</summary>
    public const char Placeholder = '*';

    /// <summary>Applies <paramref name="mask"/> to <paramref name="text"/>; an empty mask returns the text unchanged.</summary>
    public static string Apply(string text, string? mask) => Apply(text, mask, Placeholder);

    /// <summary>Applies a mask whose placeholder is <paramref name="placeholder"/> (used by the expression function <c>mask()</c>).</summary>
    public static string Apply(string text, string? mask, char placeholder)
    {
        if (string.IsNullOrEmpty(mask)) return text;
        var sb = new StringBuilder(mask.Length + text.Length);
        int at = 0;
        foreach (char p in mask)
        {
            if (p == placeholder)
            {
                if (at < text.Length) sb.Append(text[at++]);
            }
            else sb.Append(p);
        }
        if (at < text.Length) sb.Append(text, at, text.Length - at);
        return sb.ToString();
    }

    /// <summary>Null for no mask, otherwise the text cut to <see cref="MaxLength"/>.</summary>
    public static string? Normalize(string? mask) =>
        string.IsNullOrEmpty(mask) ? null : mask.Length <= MaxLength ? mask : mask[..MaxLength];
}
