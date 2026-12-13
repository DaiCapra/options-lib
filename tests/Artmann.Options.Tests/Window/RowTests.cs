using Artmann.Options.Tests.Support;

namespace Artmann.Options.Tests.Window;

public sealed class RowTests
{
    private static readonly Choice<string>[] Qualities = [new("low", "Low"), new("high", "High")];

    [Fact]
    public void A_Dropdown_Resets_To_Its_Fixed_Default()
    {
        var row = Row.Dropdown<TestOptions, string>("Quality", "Quality", o => o.Quality, (o, v) => o.Quality = v, Qualities, "low");
        var options = new TestOptions { Quality = "high" };

        row.Reset(options);

        Assert.Equal("low", options.Quality);
    }

    [Fact]
    public void A_Dropdown_Default_Can_Depend_On_The_Options()
    {
        var row = Row.Dropdown<TestOptions, string>("Quality", "Quality", o => o.Quality, (o, v) => o.Quality = v, Qualities, "low",
            defaultOf: o => o.VSync ? "high" : "low");
        var options = new TestOptions { Quality = "mid", VSync = true };

        row.Reset(options);

        Assert.Equal("high", options.Quality);
    }

    [Fact]
    public void A_Default_That_Depends_On_The_Options_Wins_Over_The_Fixed_One_For_A_Changing_List()
    {
        var row = Row.Dropdown<TestOptions, string>("Quality", "Quality", o => o.Quality, (o, v) => o.Quality = v,
            _ => Qualities, "low", o => o.Name);
        var options = new TestOptions { Name = "custom" };

        row.Reset(options);

        Assert.Equal("custom", options.Quality);
    }

    [Fact]
    public void A_Slider_Without_A_Default_Resets_To_Its_Minimum()
    {
        var row = Row.Slider<TestOptions>("Volume", "Volume", o => o.Volume, (o, v) => o.Volume = v, 0.2f, 1f);
        var options = new TestOptions { Volume = 0.9f };

        row.Reset(options);

        Assert.Equal(0.2f, options.Volume);
    }

    [Fact]
    public void A_Slider_Formats_Its_Value()
    {
        var plain = Row.Slider<TestOptions>("Volume", "Volume", o => o.Volume, (o, v) => o.Volume = v, 0f, 1f);
        var percent = Row.Slider<TestOptions>("Volume", "Volume", o => o.Volume, (o, v) => o.Volume = v, 0f, 1f,
            format: v => $"{Math.Round(v * 100)}%");

        Assert.Equal("0.5", plain.FormatValue(0.5f));
        Assert.Equal("50%", percent.FormatValue(0.5f));
    }

    [Fact]
    public void A_Text_Row_Resets_To_Its_Default_And_Keeps_Its_Placeholder()
    {
        var row = Row.Text<TestOptions>("Name", "Name", o => o.Name, (o, v) => o.Name = v, "your name", "nobody");
        var options = new TestOptions { Name = "Ada" };

        row.Reset(options);

        Assert.Equal("nobody", options.Name);
        Assert.Equal("your name", row.Placeholder);
    }

    [Fact]
    public void A_Toggle_Resets_To_Its_Default()
    {
        var row = Row.Toggle<TestOptions>("VSync", "V-sync", o => o.VSync, (o, v) => o.VSync = v, true);
        var options = new TestOptions();

        row.Reset(options);

        Assert.True(options.VSync);
    }
}
