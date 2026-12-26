using Rotula.App.Help;

namespace Rotula.Tests;

/// <summary>The static online manual in docs/help is generated from the embedded F1 help and must stay in step with it.</summary>
public class HelpSiteTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Rotula.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    [Theory]
    [InlineData("sl")]
    [InlineData("en")]
    public void Every_topic_from_the_app_has_its_section_on_the_help_site(string language)
    {
        string html = File.ReadAllText(Path.Combine(Root(), "docs", "help", language, "index.html"));
        var topics = HelpCatalog.For(language);
        Assert.Equal(12, topics.Count);
        foreach (var topic in topics)
        {
            Assert.Contains($"<section id=\"{topic.Id}\">", html);
            Assert.Contains(System.Net.WebUtility.HtmlEncode(topic.Title), html);
        }
    }

    [Fact]
    public void The_help_site_has_its_landing_page_assets_and_language_links()
    {
        string root = Path.Combine(Root(), "docs", "help");
        string landing = File.ReadAllText(Path.Combine(root, "index.html"));
        Assert.Contains("sl/index.html", landing);
        Assert.Contains("en/index.html", landing);
        Assert.True(File.Exists(Path.Combine(root, "style.css")));
        Assert.True(File.Exists(Path.Combine(root, "app.js")));
        string sl = File.ReadAllText(Path.Combine(root, "sl", "index.html"));
        Assert.Contains("../en/index.html", sl);
        Assert.Contains("<input id=\"search\"", sl);
        Assert.Contains("**C - ** /*/", sl); // mask examples keep their asterisks
    }
}
