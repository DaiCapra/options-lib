using Artmann.Options.Tests.Support;
using Super;
using Super.Ui;

namespace Artmann.Options.Super.Tests.Window;

/// <summary>The small game: no interface implemented, the plain controls, driven through the real input.</summary>
public sealed class SmallGameTests
{
    private static OptionsWindow<TestOptions> Window(FakeStore store) =>
        new OptionsWindow<TestOptions>(store)
            .Tab("display", Row.Toggle<TestOptions>("VSync", "V-sync", o => o.VSync, (o, v) => o.VSync = v))
            .Tab("audio", Row.Slider<TestOptions>("Volume", "Volume", o => o.Volume, (o, v) => o.Volume = v, 0f, 1f, 0.5f,
                format: v => $"{Math.Round(v * 100)}%"));

    [Fact]
    public void A_Toggle_Clicked_By_Id_Reaches_The_Store_After_Apply()
    {
        var store = new FakeStore();
        var window = Window(store);
        using var run = ViewGame.Show(new OptionsView<TestOptions>(window).View);

        ViewGame.Click(run, "VSync");
        Assert.Equal(true, run.Element("VSync").Checked);
        Assert.False(store.Current.VSync);
        ViewGame.Click(run, "Apply");

        Assert.True(store.Current.VSync);
    }

    [Fact]
    public void Apply_Button_Is_Disabled_Until_Something_Changes()
    {
        var window = Window(new FakeStore());
        using var run = ViewGame.Show(new OptionsView<TestOptions>(window).View);

        Assert.True(run.Element("Apply").Disabled);
        ViewGame.Click(run, "VSync");

        Assert.False(run.Element("Apply").Disabled);
    }

    [Fact]
    public void Ok_Button_Applies_And_Closes()
    {
        var store = new FakeStore();
        var window = Window(store);
        using var run = ViewGame.Show(new OptionsView<TestOptions>(window).View);

        ViewGame.Click(run, "VSync");
        ViewGame.Click(run, "Ok");

        Assert.True(store.Current.VSync);
        Assert.False(window.IsOpen);
    }

    [Fact]
    public void Another_Tab_Shows_Its_Slider_With_The_Formatted_Value()
    {
        var window = Window(new FakeStore());
        using var run = ViewGame.Show(new OptionsView<TestOptions>(window).View);

        var audio = run.Elements.First(e => e.Role == UiRole.Tab && e.Label == "audio");
        ViewGame.Click(run, ViewGame.Middle(audio.Frame));

        Assert.Equal(1, window.SelectedTab);
        Assert.Equal("0.5", run.Element("Volume").Value);
        Assert.Contains(run.ShownText, t => t.Text == "50%");
    }

#if SUPER_RIGHT_CLICK
    [Fact]
    public void Right_Click_Resets_A_Toggle_To_Its_Default()
    {
        var window = Window(new FakeStore());
        window.Options.VSync = true;
        using var run = ViewGame.Show(new OptionsView<TestOptions>(window).View);

        run.Input.Click(MouseButton.Right, ViewGame.Middle(run.Element("VSync").Frame));
        run.Ticks(3);

        Assert.False(window.Options.VSync);
    }
#endif

    [Fact]
    public void A_Confirmation_Is_Shown_And_Can_Be_Kept()
    {
        var store = new FakeStore();
        var section = new OptionsSection<TestOptions>("display",
            Row.Toggle<TestOptions>("VSync", "V-sync", o => o.VSync, (o, v) => o.VSync = v))
        {
            OnApplied = (previous, _) => new PendingConfirm<TestOptions>("keep it?", 15f, () => previous),
        };
        var window = new OptionsWindow<TestOptions>(store).Section(section);
        using var run = ViewGame.Show(new OptionsView<TestOptions>(window).View);

        ViewGame.Click(run, "VSync");
        ViewGame.Click(run, "Apply");
        Assert.NotNull(window.Confirm);
        Assert.Contains(run.ShownText, t => t.Text.StartsWith("keep it?"));
        ViewGame.Click(run, "ConfirmKeep");

        Assert.Null(window.Confirm);
        Assert.True(store.Current.VSync);
    }
}
