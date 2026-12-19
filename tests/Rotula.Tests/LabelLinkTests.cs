using System.Net;
using System.Net.Http;
using System.Text;
using Rotula.Files;

namespace Rotula.Tests;

/// <summary>The rotula: label link (a web page opens a label in the editor) and the download behind it.</summary>
public class LabelLinkTests
{
    [Theory]
    [InlineData("rotula://open?url=https%3A%2F%2Fexample.com%2Flabels%2Fbox.zpl", true, "https://example.com/labels/box.zpl")]
    [InlineData("rotula:open?url=http://example.com/a.rotula", true, "http://example.com/a.rotula")]
    [InlineData("ROTULA://open/?url=https%3A%2F%2Fexample.com%2Fbox.zpl", true, "https://example.com/box.zpl")]
    [InlineData("rotula://open?file=C%3A%5CLabels%5Cbox.rotula", false, @"C:\Labels\box.rotula")]
    [InlineData("rotula://open?file=%5C%5Cserver%5Cshare%5Cbox.zpl", false, @"\\server\share\box.zpl")]
    [InlineData("rotula://open?url=https%3A%2F%2Fexample.com%2Fa%3Fx%3D1%26y%3D2", true, "https://example.com/a?x=1&y=2")]
    public void Parses_rotula_links(string text, bool remote, string expected)
    {
        Assert.True(LabelLink.TryParse(text, out LabelLink? link));
        Assert.NotNull(link);
        Assert.Equal(remote, link!.IsRemote);
        Assert.Equal(expected, link.Location);
    }

    [Theory]
    [InlineData("")]
    [InlineData("https://example.com/a.zpl")]
    [InlineData("rotula://edit?url=https%3A%2F%2Fexample.com%2Fa.zpl")]
    [InlineData("rotula://open?url=ftp%3A%2F%2Fexample.com%2Fa.zpl")]
    [InlineData("rotula://open?url=javascript%3Aalert(1)")]
    [InlineData("rotula://open?file=relative%2Fa.rotula")]
    [InlineData("rotula://open?file=")]
    [InlineData("rotula://open")]
    public void Refuses_anything_else(string text) => Assert.False(LabelLink.TryParse(text, out _));

    [Theory]
    [InlineData("https://example.com/labels/box.zpl")]
    [InlineData("http://intranet.local/labels/box.rotula")]
    public void A_plain_web_address_IsAlsoALink(string text)
    {
        Assert.True(LabelLink.TryParseArgument(text, out LabelLink? link));
        Assert.True(link!.IsRemote);
        Assert.Equal(text, link.Location);
    }

    [Fact]
    public void An_existing_file_path_is_not_a_link() =>
        Assert.False(LabelLink.TryParseArgument(@"C:\Labels\box.rotula", out _));

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(answer(request));
    }

    [Fact]
    public async Task A_zpl_label_is_downloaded_to_a_zpl_file_named_after_the_address()
    {
        string folder = AppTestSupport.TempDir();
        try
        {
            const string zpl = "^XA^PW400^LL200^FO10,10^FDHi^FS^XZ";
            var http = new HttpClient(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(zpl, Encoding.UTF8) }));
            string path = await LabelLinkFetcher.DownloadAsync("https://example.com/labels/box.zpl?download=1", folder, http);

            Assert.True(File.Exists(path));
            Assert.EndsWith("-box.zpl", path, StringComparison.Ordinal);
            Assert.Equal(zpl, File.ReadAllText(path));
            string again = await LabelLinkFetcher.DownloadAsync("https://example.com/labels/box.zpl?download=1", folder, http);
            Assert.Equal(path, again); // the same address gives the same file, so opening it twice does not pile up copies
        }
        finally { try { Directory.Delete(folder, recursive: true); } catch (IOException) { } }
    }

    [Fact]
    public async Task A_json_label_is_downloaded_to_a_rotula_file()
    {
        string folder = AppTestSupport.TempDir();
        try
        {
            const string json = "{\"formatVersion\":1,\"label\":{},\"elements\":[]}";
            var http = new HttpClient(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8) }));
            string path = await LabelLinkFetcher.DownloadAsync("https://example.com/labels/box.bin", folder, http);
            Assert.EndsWith("-box.rotula", path, StringComparison.Ordinal);
            Assert.Equal(json, File.ReadAllText(path));
        }
        finally { try { Directory.Delete(folder, recursive: true); } catch (IOException) { } }
    }

    [Fact]
    public async Task The_file_name_from_Content_Disposition_is_used_and_made_safe()
    {
        string folder = AppTestSupport.TempDir();
        try
        {
            var http = new HttpClient(new FakeHandler(_ =>
            {
                var r = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("^XA^XZ") };
                r.Content.Headers.ContentDisposition = new System.Net.Http.Headers.ContentDispositionHeaderValue("attachment") { FileName = "\"et:ik*eta.zpl\"" };
                return r;
            }));
            string path = await LabelLinkFetcher.DownloadAsync("https://example.com/get?id=7", folder, http);
            string name = Path.GetFileName(path);
            Assert.EndsWith(".zpl", name, StringComparison.Ordinal);
            Assert.Contains("eta", name, StringComparison.Ordinal);
            Assert.DoesNotContain(':', name);
            Assert.DoesNotContain('*', name);
        }
        finally { try { Directory.Delete(folder, recursive: true); } catch (IOException) { } }
    }

    [Fact]
    public async Task An_http_error_throws_so_the_caller_can_tell_the_user()
    {
        string folder = AppTestSupport.TempDir();
        try
        {
            var http = new HttpClient(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)));
            await Assert.ThrowsAsync<HttpRequestException>(() => LabelLinkFetcher.DownloadAsync("https://example.com/missing.zpl", folder, http));
            Assert.Empty(Directory.GetFiles(folder)); // nothing is left behind on a failure
        }
        finally { try { Directory.Delete(folder, recursive: true); } catch (IOException) { } }
    }
}
