using Artmann.Options.Super.Tests.Window;
using Artmann.Options.Tests.Support;

namespace Artmann.Options.Super.Tests.Screen;

/// <summary>The screen section drawn with the plain controls, through the real input.</summary>
public sealed class ScreenSectionDrawingTests
{
    private static OptionsStore<GameOptions> Store(WindowMode? mode = null) => new(new MemoryOptionsFile<GameOptions>(
        mode is null ? null : new GameOptions { screen = new ScreenOptions { windowMode = mode.Value } }));

    private static ScreenSection<GameOptions> Section(IScreen? screen, IOptionsStore<GameOptions> store) =>
        new(o => o.screen, (o, s) => o.screen = s, () => screen, store: store);

    [Fact]
    public void The_Small_Game_Draws_The_Section_Headless()
    {
        var screen = new SuperScreen(new global::Super.GameDisplay(), new global::Super.Graphics());
        var store = Store(screen.Mode);
        var window = new OptionsWindow<GameOptions>(store).Section(Section(screen, store));
        using var run = ViewGame.Show(new OptionsView<GameOptions>(window).View);

        Assert.True(run.Element("VSync").Frame.Width > 0);
        Assert.True(run.Element("WindowMode").Disabled == false);

        ViewGame.Click(run, "VSync");
        ViewGame.Click(run, "Apply");

        Assert.True(store.Current.screen.vSync);
        Assert.Null(window.Confirm);
    }

    [Fact]
    public void The_Resolution_Row_Draws_Disabled_Without_A_Monitor()
    {
        var store = Store();
        var window = new OptionsWindow<GameOptions>(store).Section(Section(null, store));
        using var run = ViewGame.Show(new OptionsView<GameOptions>(window).View);

        Assert.True(run.Element("Resolution").Disabled);
        Assert.True(run.Element("Display").Disabled);
    }

    [Fact]
    public void The_Resolution_And_Display_Rows_Draw_Enabled_With_Monitors_And_Show_The_Window_Size()
    {
        var screen = FakeScreen.Live();
        var store = Store();
        var window = new OptionsWindow<GameOptions>(store).Section(Section(screen, store));
        using var run = ViewGame.Show(new OptionsView<GameOptions>(window).View);

        Assert.False(run.Element("Resolution").Disabled);
        Assert.False(run.Element("Display").Disabled);
        Assert.Equal("1600x900", run.Element("Resolution").Value);
        Assert.Equal("Display 1: Panel", run.Element("Display").Value);
    }

    [Fact]
    public void Picking_A_Resolution_Changes_The_Live_Window_On_Apply_And_Asks_To_Keep_It()
    {
        var screen = FakeScreen.Live();
        var store = Store();
        var window = new OptionsWindow<GameOptions>(store).Section(Section(screen, store));
        using var run = ViewGame.Show(new OptionsView<GameOptions>(window).View);

        ViewGame.Click(run, "Resolution");
        var small = run.Elements.Single(e => e.Role == global::Super.Ui.UiRole.MenuItem && e.Label == "1280x720");
        ViewGame.Click(run, ViewGame.Middle(small.Frame));
        ViewGame.Click(run, "Apply");

        Assert.Equal(new ScreenSize(1280, 720), screen.Size);
        Assert.NotNull(window.Confirm);
    }
}
