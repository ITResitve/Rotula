using System.Net.Http;
using System.Security.Cryptography;
using System.Text;

namespace Rotula.Files;

/// <summary>
/// A label link that a web page can use: <c>rotula://open?url=https%3A%2F%2Fexample.com%2Fetiketa.zpl</c> opens a label
/// from a web server and <c>rotula://open?file=C%3A%5CLabels%5Cbox.rotula</c> one from this computer. A plain http(s)
/// address is accepted as a link to a label on the web as well.
/// </summary>
/// <param name="IsRemote">True when the label is on a web server and has to be downloaded first.</param>
/// <param name="Location">The absolute http(s) address, or the fully qualified path of the label file.</param>
public sealed record LabelLink(bool IsRemote, string Location)
{
    /// <summary>The URL scheme a web page uses: <c>rotula:</c>.</summary>
    public const string Scheme = "rotula";

    /// <summary>Reads a <c>rotula://open?url=…</c> or <c>rotula://open?file=…</c> link.</summary>
    /// <param name="text">The link as the browser passes it to the program.</param>
    /// <param name="link">The link, or null when the text is not a usable label link.</param>
    public static bool TryParse(string? text, out LabelLink? link)
    {
        link = null;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string s = text.Trim().Trim('"');
        if (!s.StartsWith(Scheme + ":", StringComparison.OrdinalIgnoreCase)) return false;
        string rest = s[(Scheme.Length + 1)..];
        if (rest.StartsWith("//", StringComparison.Ordinal)) rest = rest[2..];
        int q = rest.IndexOf('?');
        string action = (q < 0 ? rest : rest[..q]).Trim('/');
        if (action.Length > 0 && !string.Equals(action, "open", StringComparison.OrdinalIgnoreCase)) return false;
        string query = q < 0 ? string.Empty : rest[(q + 1)..];

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = pair.IndexOf('=');
            if (eq <= 0) continue;
            string key = Uri.UnescapeDataString(pair[..eq].Replace('+', ' '));
            string value = Uri.UnescapeDataString(pair[(eq + 1)..].Replace('+', ' '));
            if (key is "url" or "file") values[key] = value;
        }

        if (values.TryGetValue("url", out string? url) && IsWebAddress(url))
        {
            link = new LabelLink(true, new Uri(url).AbsoluteUri);
            return true;
        }
        if (values.TryGetValue("file", out string? file) && Path.IsPathFullyQualified(file))
        {
            link = new LabelLink(false, file);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Reads a program argument: a <c>rotula:</c> link, or a plain http(s) address of a label on the web. Anything else
    /// (for example a file path, which the program already handles) gives false.
    /// </summary>
    /// <param name="text">The first argument the program was started with.</param>
    /// <param name="link">The link, or null.</param>
    public static bool TryParseArgument(string? text, out LabelLink? link)
    {
        if (TryParse(text, out link)) return true;
        link = null;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string s = text.Trim().Trim('"');
        if (!IsWebAddress(s)) return false;
        link = new LabelLink(true, new Uri(s).AbsoluteUri);
        return true;
    }

    private static bool IsWebAddress(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out Uri? uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}

/// <summary>
/// Downloads a label from a web address for opening in the editor. The file goes to <c>%AppData%\Rotula\links</c>
/// under a safe name (a hash of the address keeps two links with the same file name apart); the format is recognised from
/// the first non-blank character: a JSON object is a .rotula, anything else is treated as ZPL.
/// </summary>
public static class LabelLinkFetcher
{
    /// <summary>Longest label accepted from a web address: 32 MiB.</summary>
    public const long MaxBytes = 32L * 1024 * 1024;

    private static readonly HttpClient SharedHttp = CreateHttp();

    private static HttpClient CreateHttp()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Rotula");
        return client;
    }

    /// <summary>Folder in which downloaded labels are kept.</summary>
    public static string DefaultFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Rotula", "links");

    /// <summary>Downloads the label and returns the path of the saved file.</summary>
    /// <param name="url">The absolute http(s) address.</param>
    /// <param name="folder">Where to keep the download; null for <see cref="DefaultFolder"/>.</param>
    /// <param name="http">The HTTP client to use; null for the shared one. Tests pass one with a fake handler.</param>
    /// <param name="ct">Cancellation.</param>
    public static async Task<string> DownloadAsync(string url, string? folder = null, HttpClient? http = null, CancellationToken ct = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("Not an http(s) address: " + url, nameof(url));

        using HttpResponseMessage response = await (http ?? SharedHttp)
            .GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException("HTTP " + (int)response.StatusCode + " " + response.ReasonPhrase);

        using var ms = new MemoryStream();
        await using (Stream stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
        {
            byte[] buffer = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(buffer.AsMemory(), ct).ConfigureAwait(false)) > 0)
            {
                if (ms.Length + read > MaxBytes) throw new InvalidDataException("The label is larger than " + (MaxBytes / (1024 * 1024)) + " MB.");
                ms.Write(buffer, 0, read);
            }
        }

        byte[] bytes = ms.ToArray();
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(uri.AbsoluteUri)))[..8].ToLowerInvariant();
        string extension = LooksLikeJson(bytes) ? ".rotula" : ".zpl";
        string name = hash + "-" + SafeName(response, uri) + extension;
        string targetFolder = folder ?? DefaultFolder;
        try
        {
            Directory.CreateDirectory(targetFolder);
            string path = Path.Combine(targetFolder, name);
            await File.WriteAllBytesAsync(path, bytes, ct).ConfigureAwait(false);
            return path;
        }
        catch (Exception ex) when (folder is null && ex is UnauthorizedAccessException or IOException)
        {
            // A locked-down profile or a sandbox can refuse the links folder; the per-user temporary folder is the fallback.
            targetFolder = Path.Combine(Path.GetTempPath(), "Rotula", "links");
            Directory.CreateDirectory(targetFolder);
            string path = Path.Combine(targetFolder, name);
            await File.WriteAllBytesAsync(path, bytes, ct).ConfigureAwait(false);
            return path;
        }
    }

    /// <summary>Gets a presentable base name from Content-Disposition or the last segment of the address.</summary>
    private static string SafeName(HttpResponseMessage response, Uri uri)
    {
        string name = response.Content.Headers.ContentDisposition?.FileNameStar
                      ?? response.Content.Headers.ContentDisposition?.FileName
                      ?? string.Empty;
        name = name.Trim('"');
        if (name.Length == 0)
        {
            string last = uri.AbsolutePath.TrimEnd('/');
            name = last.Length > 0 ? last[(last.LastIndexOf('/') + 1)..] : string.Empty;
            try { name = Uri.UnescapeDataString(name); } catch (UriFormatException) { /* keep the escaped text */ }
        }
        name = Path.GetFileNameWithoutExtension(name);
        var sb = new StringBuilder(name.Length);
        foreach (char ch in name)
        {
            sb.Append(ch < ' ' || ch > '~' || Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch);
            if (sb.Length >= 60) break;
        }
        string result = sb.ToString().Trim('.', ' ');
        return result.Length == 0 ? "label" : result;
    }

    private static bool LooksLikeJson(byte[] bytes)
    {
        int i = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
        for (; i < bytes.Length; i++)
        {
            if (bytes[i] == (byte)' ' || bytes[i] == (byte)'\t' || bytes[i] == (byte)'\r' || bytes[i] == (byte)'\n') continue;
            return bytes[i] == (byte)'{';
        }
        return false;
    }
}
