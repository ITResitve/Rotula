using Rotula.Core.Elements;
using Rotula.Core.Model;
using Rotula.Core.Variables;
using Rotula.Core.Zpl;

namespace Rotula.Core.Imaging;

/// <summary>
/// Resolves a variable image for one record. The path template (<see cref="ImageElement.SourceTemplate"/>, for example
/// <c>C:\pics\{{sku}}.png</c>) is filled in from the record; the file is decoded by the registered <see cref="Loader"/>
/// and becomes this record's source. When the path is empty or the file cannot be read the element keeps its static
/// <see cref="ImageElement.Source"/>, which is the fallback image.
/// </summary>
public static class ImageFileSource
{
    /// <summary>Decodes an image file to a luminance bitmap, or returns null when it cannot be read. The host sets this once.</summary>
    public static Func<string, GrayscaleBitmap?>? Loader { get; set; }

    /// <summary>The element with its image loaded for this record, or the element unchanged when its static image is used.</summary>
    public static ImageElement Resolve(ImageElement element, LabelDocument doc, IReadOnlyDictionary<string, string>? data)
    {
        if (string.IsNullOrEmpty(element.SourceTemplate) || Loader is null) return element;
        string path;
        try
        {
            path = VariableResolver.Resolve(element.SourceTemplate, data, doc.Variables, element.Id, new List<Validation.ValidationIssue>()).Trim();
        }
        catch (Exception)
        {
            return element; // an unusable template uses the fallback, like a missing file
        }
        if (path.Length == 0) return element;
        GrayscaleBitmap? loaded;
        try
        {
            loaded = Loader(path);
        }
        catch (Exception)
        {
            loaded = null; // a damaged or unsupported image uses the fallback, never stops the label
        }
        return loaded is null ? element : element.WithSource(loaded);
    }
}
