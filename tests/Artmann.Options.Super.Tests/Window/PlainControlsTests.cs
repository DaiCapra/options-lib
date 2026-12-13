using System.Numerics;
using Artmann.Options.Tests.Support;
using Super;
using Super.Ui;

namespace Artmann.Options.Super.Tests.Window;

/// <summary>The plain dropdown, text and slider rows, driven through the real input.</summary>
public sealed class PlainControlsTests
{
    private static readonly Choice<string>[] Qualities = [new("low", "Low"), new("high", "High")];

    private static OptionsWindow<TestOptions> Window(FakeStore store) =>
        new OptionsWindow<TestOptions>(store, new OptionsWindowSettings { Search = false })
            .Tab("main",
                Row.Dropdown<TestOptions, string>("Quality", "Quality", o => o.Quality, (o, v) => o.Quality = v, Qualities, "low"),
                Row.Text<TestOptions>("Name", "Name", o => o.Name, (o, v) => o.Name = v, "your name", "nobody"),
                Row.Slider<TestOptions>("Volume", "Volume", o => o.Volume, (o, v) => o.Volume = v, 0f, 1f, 0.5f));

    private static Vector2 Along(UiRect frame, float t) => new(frame.X + frame.Width * t, frame.Y + frame.Height / 2f);

    [Fact]
    public void Picking_Another_Choice_In_A_Dropdown_Changes_The_Working_Copy()
    {
        var window = Window(new FakeStore());
        using var run = ViewGame.Show(new OptionsView<TestOptions>(window).View);
        Assert.Equal("High", run.Element("Quality").Value);

        ViewGame.Click(run, "Quality");
        var low = run.Elements.Single(e => e.Role == UiRole.MenuItem && e.Label == "Low");
        ViewGame.Click(run, ViewGame.Middle(low.Frame));

        Assert.Equal("low", window.Options.Quality);
        Assert.Equal("Low", run.Element("Quality").Value);
    }

#if SUPER_RIGHT_CLICK
    [Fact]
    public void Right_Click_Resets_A_Dropdown_To_Its_Default()
    {
        var window = Window(new FakeStore());
        window.Options.Quality = "high";
        using var run = ViewGame.Show(new OptionsView<TestOptions>(window).View);

        run.Input.Click(MouseButton.Right, ViewGame.Middle(run.Element("Quality").Frame));
        run.Ticks(3);

        Assert.Equal("low", window.Options.Quality);
    }
#endif

    [Fact]
    public void Typing_In_A_Text_Row_Changes_The_Working_Copy()
    {
        var window = Window(new FakeStore());
        using var run = ViewGame.Show(new OptionsView<TestOptions>(window).View);

        ViewGame.Click(run, "Name");
        run.Input.Type("Ada");
        run.Ticks(2);

        Assert.Equal("Ada", window.Options.Name);
    }

#if SUPER_RIGHT_CLICK
    [Fact]
    public void Right_Click_Resets_A_Text_Row_To_Its_Default()
    {
        var window = Window(new FakeStore());
        window.Options.Name = "Ada";
        using var run = ViewGame.Show(new OptionsView<TestOptions>(window).View);

        run.Input.Click(MouseButton.Right, ViewGame.Middle(run.Element("Name").Frame));
        run.Ticks(3);

        Assert.Equal("nobody", window.Options.Name);
    }
#endif

    [Fact]
    public void Pressing_The_Slider_Track_Sets_The_Value_And_Its_Text()
    {
        var window = Window(new FakeStore());
        using var run = ViewGame.Show(new OptionsView<TestOptions>(window).View);

        ViewGame.Click(run, Along(run.Element("Volume").Frame, 0.8f));

        // The track is a little narrower than the frame, so the value is near the point pressed, not exactly it.
        Assert.Equal(0.8f, window.Options.Volume, 1);
        var text = window.Options.Volume.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        Assert.Contains(run.ShownText, t => t.Text == text);
    }

    [Fact]
    public void Dragging_The_Slider_Follows_The_Mouse()
    {
        var window = Window(new FakeStore());
        using var run = ViewGame.Show(new OptionsView<TestOptions>(window).View);
        var frame = run.Element("Volume").Frame;

        run.Input.MoveMouse(Along(frame, 0.5f));
        run.Input.Hold(MouseButton.Left);
        run.Ticks(1);
        run.Input.MoveMouse(Along(frame, 0.2f));
        run.Ticks(2);
        run.Input.Release(MouseButton.Left);
        run.Ticks(1);

        Assert.Equal(0.2f, window.Options.Volume, 1);
    }

#if SUPER_RIGHT_CLICK
    [Fact]
    public void Right_Click_Resets_The_Slider_To_Its_Default()
    {
        var window = Window(new FakeStore());
        window.Options.Volume = 0.9f;
        using var run = ViewGame.Show(new OptionsView<TestOptions>(window).View);

        run.Input.Click(MouseButton.Right, ViewGame.Middle(run.Element("Volume").Frame));
        run.Ticks(3);

        Assert.Equal(0.5f, window.Options.Volume, 3);
    }
#endif
}
