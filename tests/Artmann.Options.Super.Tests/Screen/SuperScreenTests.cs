using Artmann.Options.Tests.Support;
using Super;

namespace Artmann.Options.Super.Tests.Screen;

public sealed class SuperScreenTests
{
    private static SuperScreen Make(out GameDisplay display, out Graphics graphics)
    {
        display = new GameDisplay();
        graphics = new Graphics();
        return new SuperScreen(display, graphics);
    }

    [Fact]
    public void A_Display_Without_A_Live_Window_Has_No_Size_Or_Monitors()
    {
        var screen = Make(out _, out _);

        Assert.Equal(WindowMode.Windowed, screen.Mode);
        Assert.Null(screen.Size);
        Assert.Null(screen.MonitorIndex);
        Assert.Empty(screen.Monitors);
        Assert.False(screen.Framed);
    }

    [Fact]
    public void The_Window_Modes_Match_Supers_Numbers()
    {
        foreach (var mode in Enum.GetValues<global::Super.WindowMode>())
        {
            Assert.Equal(Enum.GetName(mode), Enum.GetName((WindowMode)(int)mode));
        }
    }

    [Fact]
    public void Apply_Leaves_A_Display_Without_A_Live_Window_Alone()
    {
        var screen = Make(out var display, out _);

        ScreenChoices.Apply(new ScreenOptions { windowMode = WindowMode.Windowed }, screen);

        Assert.Null(display.Size);
    }

    [Fact]
    public void SetMode_Passes_Supers_Checks_On_Size_And_Monitor()
    {
        var screen = Make(out _, out _);

        screen.SetMode(WindowMode.Fullscreen, new ScreenSize(1280, 720), 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => screen.SetMode(WindowMode.Windowed, new ScreenSize(0, 720)));
        Assert.Throws<ArgumentOutOfRangeException>(() => screen.SetMode(WindowMode.Windowed, null, -1));
    }

    [Fact]
    public void Borderless_Fullscreen_With_A_Size_Is_Refused_As_Super_Refuses_It()
    {
        var screen = Make(out _, out _);

        Assert.Throws<ArgumentOutOfRangeException>(() => screen.SetMode(WindowMode.BorderlessFullscreen, new ScreenSize(1, 1)));
    }

    [Fact]
    public void The_Frame_Settings_Are_The_Graphics_Screen_Settings()
    {
        var screen = Make(out _, out var graphics);

        screen.VSync = true;
        screen.MaxFramesPerSecond = 90;
        screen.RenderScale = 0.75f;

        Assert.True(graphics.Screen.Vsync);
        Assert.Equal(90, graphics.Screen.MaxFramesPerSecond);
        Assert.Equal(0.75f, graphics.Screen.RenderScale);

        graphics.Screen.MaxFramesPerSecond = 200;
        Assert.Equal(200, screen.MaxFramesPerSecond);
    }

    [Fact]
    public void The_Menu_Is_Capped_And_The_Game_Takes_The_Chosen_Rate()
    {
        var applier = new ScreenApplier();
        var screen = Make(out _, out var graphics);
        var options = new ScreenOptions();

        applier.Apply(options, screen, inMenu: true);
        Assert.Equal(60, graphics.Screen.MaxFramesPerSecond);

        applier.Apply(options, screen, inMenu: false);
        Assert.Equal(144, graphics.Screen.MaxFramesPerSecond);
    }

    [Fact]
    public void A_Graphics_Reload_Gets_The_Players_Screen_Back()
    {
        var applier = new ScreenApplier();
        var screen = Make(out _, out var graphics);
        var options = new ScreenOptions { vSync = true, renderScale = 0.75f };
        applier.Apply(options, screen, inMenu: false);

        // The graphics file's screen: no limit, no vsync, full scale.
        graphics.Apply(new Graphics());
        applier.Forget();
        applier.Apply(options, screen, inMenu: false);

        Assert.Equal(144, graphics.Screen.MaxFramesPerSecond);
        Assert.True(graphics.Screen.Vsync);
        Assert.Equal(0.75f, graphics.Screen.RenderScale);
    }

    [Fact]
    public void ReadLive_Takes_The_Mode_From_A_Display_And_Keeps_The_Size_It_Doesnt_Know()
    {
        var screen = Make(out _, out _);
        var options = new ScreenOptions { windowMode = WindowMode.Windowed, resolutionWidth = 800, resolutionHeight = 600, displayIndex = 2 };

        var live = ScreenApplier.ReadLive(options, screen);

        Assert.Equal(WindowMode.Windowed, live.windowMode);
        Assert.Equal(2, live.displayIndex);
        Assert.Equal(800, live.resolutionWidth);
    }
}
