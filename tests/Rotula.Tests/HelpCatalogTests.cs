using Rotula.App.Help;

namespace Rotula.Tests;

/// <summary>The embedded F1 help has the same topics in Slovenian and English and the text is never empty.</summary>
public class HelpCatalogTests
{
    private static readonly string[] Expected =
        { "overview", "text", "barcodes", "images", "shapes", "arrange", "variables", "data", "zpl", "printing", "label-setup", "keyboard" };

    [Fact]
    public void Both_languages_have_the_same_non_empty_topics()
    {
        var sl = HelpCatalog.For("sl");
        var en = HelpCatalog.For("en");
        Assert.Equal(Expected, sl.Select(t => t.Id).ToArray());
        Assert.Equal(Expected, en.Select(t => t.Id).ToArray());
        Assert.All(sl.Concat(en), t => { Assert.False(string.IsNullOrWhiteSpace(t.Title)); Assert.True(t.Body.Length > 100, t.Id); });
        Assert.Contains("{{ime}}", sl.Single(t => t.Id == "variables").Body);
        Assert.Contains("^GFA", sl.Single(t => t.Id == "images").Body);
        Assert.Contains("F1", sl.Single(t => t.Id == "overview").Body);
    }

    [Fact]
    public void An_unknown_topic_falls_back_to_the_overview()
    {
        Assert.Equal("overview", HelpCatalog.Find("sl", "nope").Id);
        Assert.Equal("overview", HelpCatalog.Find("sl", null).Id);
        Assert.Equal("barcodes", HelpCatalog.Find("en", "barcodes").Id);
        Assert.Equal("Pregled in prvi koraki", HelpCatalog.Find("sl", "overview").Title);
    }

    [Theory]
    [InlineData("sl")]
    [InlineData("en")]
    public void The_topics_cover_the_main_designer_workflows(string language)
    {
        var all = string.Concat(HelpCatalog.For(language).Select(t => t.Body));
        Assert.Contains("mask", all, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("allergen", all, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("^GFA", all);
        Assert.Contains("Ctrl+Z", all);
        Assert.Contains("{{", all);
    }
}
