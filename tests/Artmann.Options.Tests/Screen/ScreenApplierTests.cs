using Artmann.Options.Tests.Support;

namespace Artmann.Options.Tests.Screen;

public class ScreenApplierTests
{
    [Fact]
    public void The_Menu_Is_Capped_And_The_Game_Takes_The_Chosen_Rate()
    {
        var applier = new ScreenApplier();
        var screen = new FakeScreen();
        var options = new ScreenOptions();

        applier.Apply(options, screen, inMenu: true);
        Assert.Equal(60, screen.MaxFramesPerSecond);

        applier.Apply(options, screen, inMenu: false);
        Assert.Equal(144, screen.MaxFramesPerSecond);

        applier.Apply(new ScreenOptions { limitMenuFps = false, targetFrameRate = 90, vSync = true }, screen, inMenu: true);
        Assert.Equal(90, screen.MaxFramesPerSecond);
        Assert.True(screen.VSync);
    }

    [Fact]
    public void The_Menu_Cap_Keeps_A_Lower_Chosen_Rate()
    {
        var applier = new ScreenApplier();
        var screen = new FakeScreen();

        applier.Apply(new ScreenOptions { targetFrameRate = 30 }, screen, inMenu: true);

        Assert.Equal(30, screen.MaxFramesPerSecond);
    }

    [Fact]
    public void The_Menu_Cap_Applies_To_An_Unlimited_Rate_And_Follows_The_Setting()
    {
        var applier = new ScreenApplier { MenuFrameRate = 40 };
        var screen = new FakeScreen();

        applier.Apply(new ScreenOptions { targetFrameRate = 0 }, screen, inMenu: true);

        Assert.Equal(40, screen.MaxFramesPerSecond);
    }

    [Fact]
    public void A_Value_Set_Elsewhere_Stays_Until_An_Option_Changes()
    {
        var applier = new ScreenApplier();
        var screen = new FakeScreen();
        var options = new ScreenOptions();
        applier.Apply(options, screen, inMenu: false);

        screen.MaxFramesPerSecond = 200;
        screen.RenderScale = 0.8f;
        applier.Apply(options, screen, inMenu: false);

        Assert.Equal(200, screen.MaxFramesPerSecond);
        Assert.Equal(0.8f, screen.RenderScale);

        applier.Apply(options with { targetFrameRate = 60 }, screen, inMenu: false);
        Assert.Equal(60, screen.MaxFramesPerSecond);
    }

    [Fact]
    public void The_Render_Scale_Is_Clamped_To_Half_To_One()
    {
        var applier = new ScreenApplier();
        var screen = new FakeScreen();

        applier.Apply(new ScreenOptions { renderScale = 0.1f }, screen, inMenu: false);

        Assert.Equal(0.5f, screen.RenderScale);
    }

    [Fact]
    public void A_Graphics_Reload_Gets_The_Players_Screen_Back()
    {
        var applier = new ScreenApplier();
        var screen = new FakeScreen();
        var options = new ScreenOptions { vSync = true, renderScale = 0.75f };
        applier.Apply(options, screen, inMenu: false);

        // The graphics file's screen: no limit, no vsync, full scale.
        screen.MaxFramesPerSecond = 0;
        screen.VSync = false;
        screen.RenderScale = 1f;
        applier.Forget();
        applier.Apply(options, screen, inMenu: false);

        Assert.Equal(144, screen.MaxFramesPerSecond);
        Assert.True(screen.VSync);
        Assert.Equal(0.75f, screen.RenderScale);
    }

    [Fact]
    public void ReadLive_Keeps_The_Options_Without_A_Screen()
    {
        var options = new ScreenOptions { resolutionWidth = 800 };

        Assert.Same(options, ScreenApplier.ReadLive(options, null));
    }

    [Fact]
    public void ReadLive_Takes_The_Mode_From_The_Screen_And_Keeps_The_Size_It_Doesnt_Know()
    {
        var screen = new FakeScreen();
        var options = new ScreenOptions { windowMode = WindowMode.Fullscreen, resolutionWidth = 800, resolutionHeight = 600, displayIndex = 2 };

        var live = ScreenApplier.ReadLive(options, screen);

        Assert.Equal(screen.Mode, live.windowMode);
        Assert.Equal(2, live.displayIndex);
        Assert.Equal(800, live.resolutionWidth);
        Assert.Equal(600, live.resolutionHeight);
    }

    [Fact]
    public void ReadLive_Takes_The_Size_And_Monitor_Of_A_Live_Window()
    {
        var screen = FakeScreen.Live();
        screen.MonitorIndex = 1;
        var options = new ScreenOptions { windowMode = WindowMode.Fullscreen, resolutionWidth = 800, resolutionHeight = 600, displayIndex = 0 };

        var live = ScreenApplier.ReadLive(options, screen);

        Assert.Equal(WindowMode.Windowed, live.windowMode);
        Assert.Equal((1600, 900), (live.resolutionWidth, live.resolutionHeight));
        Assert.Equal(1, live.displayIndex);
    }

    [Fact]
    public void ReadLive_Keeps_The_Stored_Size_In_Borderless_Fullscreen()
    {
        var screen = FakeScreen.Live();
        screen.Mode = WindowMode.BorderlessFullscreen;
        screen.Size = FakeScreen.Panel.Size;
        var options = new ScreenOptions { resolutionWidth = 1280, resolutionHeight = 720 };

        var live = ScreenApplier.ReadLive(options, screen);

        Assert.Equal(WindowMode.BorderlessFullscreen, live.windowMode);
        Assert.Equal((1280, 720), (live.resolutionWidth, live.resolutionHeight));
    }

    [Fact]
    public void RestoreWindow_Takes_The_Live_Window_To_The_Options()
    {
        var screen = FakeScreen.Live();
        var options = new ScreenOptions { windowMode = WindowMode.Windowed, resolutionWidth = 1280, resolutionHeight = 720, displayIndex = 1 };

        new ScreenApplier().RestoreWindow(options, screen);

        Assert.Equal((WindowMode.Windowed, new ScreenSize(1280, 720), 1), Assert.Single(screen.Requests));
        Assert.Equal(new ScreenSize(1280, 720), screen.Size);
        Assert.Equal(1, screen.MonitorIndex);
    }

    [Fact]
    public void RestoreWindow_Leaves_A_Window_That_Is_Already_Right()
    {
        var screen = FakeScreen.Live();
        var options = new ScreenOptions { windowMode = WindowMode.Windowed, resolutionWidth = 1600, resolutionHeight = 900 };

        new ScreenApplier().RestoreWindow(options, screen);

        Assert.Empty(screen.Requests);
    }

    [Fact]
    public void RestoreWindow_Leaves_A_Screen_Without_A_Window()
    {
        var screen = new FakeScreen();

        new ScreenApplier().RestoreWindow(new ScreenOptions { windowMode = WindowMode.Fullscreen }, screen);

        Assert.Empty(screen.Requests);
    }

    [Fact]
    public void WindowChanged_Sees_Mode_Size_And_Display_But_Not_Frame_Settings()
    {
        var before = new ScreenOptions { windowMode = WindowMode.Windowed };

        Assert.False(ScreenApplier.WindowChanged(before, before with { vSync = true, targetFrameRate = 30 }));
        Assert.True(ScreenApplier.WindowChanged(before, before with { windowMode = WindowMode.Fullscreen }));
        Assert.True(ScreenApplier.WindowChanged(before, before with { resolutionWidth = 1 }));
        Assert.True(ScreenApplier.WindowChanged(before, before with { resolutionHeight = 1 }));
        Assert.True(ScreenApplier.WindowChanged(before, before with { displayIndex = 1 }));
    }

    [Fact]
    public void WithWindowOf_Takes_Only_The_Window_Fields()
    {
        var current = new ScreenOptions { windowMode = WindowMode.Fullscreen, resolutionWidth = 1, displayIndex = 1, vSync = true };
        var previous = new ScreenOptions { windowMode = WindowMode.Windowed, resolutionWidth = 9, resolutionHeight = 8, displayIndex = 0 };

        var reverted = ScreenApplier.WithWindowOf(current, previous);

        Assert.Equal(WindowMode.Windowed, reverted.windowMode);
        Assert.Equal(9, reverted.resolutionWidth);
        Assert.Equal(8, reverted.resolutionHeight);
        Assert.Equal(0, reverted.displayIndex);
        Assert.True(reverted.vSync);
    }
}
