using Super;

namespace Artmann.Options.Tests.Screen;

public class ScreenApplierTests
{
    [Fact]
    public void The_Menu_Is_Capped_And_The_Game_Takes_The_Chosen_Rate()
    {
        var applier = new ScreenApplier();
        var graphics = new Graphics();
        var options = new ScreenOptions();

        applier.Apply(options, graphics, inMenu: true);
        Assert.Equal(60, graphics.Screen.MaxFramesPerSecond);

        applier.Apply(options, graphics, inMenu: false);
        Assert.Equal(144, graphics.Screen.MaxFramesPerSecond);

        applier.Apply(new ScreenOptions { limitMenuFps = false, targetFrameRate = 90, vSync = true }, graphics, inMenu: true);
        Assert.Equal(90, graphics.Screen.MaxFramesPerSecond);
        Assert.True(graphics.Screen.Vsync);
    }

    [Fact]
    public void The_Menu_Cap_Keeps_A_Lower_Chosen_Rate()
    {
        var applier = new ScreenApplier();
        var graphics = new Graphics();

        applier.Apply(new ScreenOptions { targetFrameRate = 30 }, graphics, inMenu: true);

        Assert.Equal(30, graphics.Screen.MaxFramesPerSecond);
    }

    [Fact]
    public void The_Menu_Cap_Applies_To_An_Unlimited_Rate_And_Follows_The_Setting()
    {
        var applier = new ScreenApplier { MenuFrameRate = 40 };
        var graphics = new Graphics();

        applier.Apply(new ScreenOptions { targetFrameRate = 0 }, graphics, inMenu: true);

        Assert.Equal(40, graphics.Screen.MaxFramesPerSecond);
    }

    [Fact]
    public void A_Value_Set_Elsewhere_Stays_Until_An_Option_Changes()
    {
        var applier = new ScreenApplier();
        var graphics = new Graphics();
        var options = new ScreenOptions();
        applier.Apply(options, graphics, inMenu: false);

        graphics.Screen.MaxFramesPerSecond = 200;
        graphics.Screen.RenderScale = 0.8f;
        applier.Apply(options, graphics, inMenu: false);

        Assert.Equal(200, graphics.Screen.MaxFramesPerSecond);
        Assert.Equal(0.8f, graphics.Screen.RenderScale);

        applier.Apply(options with { targetFrameRate = 60 }, graphics, inMenu: false);
        Assert.Equal(60, graphics.Screen.MaxFramesPerSecond);
    }

    [Fact]
    public void The_Render_Scale_Is_Clamped_To_Half_To_One()
    {
        var applier = new ScreenApplier();
        var graphics = new Graphics();

        applier.Apply(new ScreenOptions { renderScale = 0.1f }, graphics, inMenu: false);

        Assert.Equal(0.5f, graphics.Screen.RenderScale);
    }

    [Fact]
    public void A_Graphics_Reload_Gets_The_Players_Screen_Back()
    {
        var applier = new ScreenApplier();
        var graphics = new Graphics();
        var options = new ScreenOptions { vSync = true, renderScale = 0.75f };
        applier.Apply(options, graphics, inMenu: false);

        // The graphics file's screen: no limit, no vsync, full scale.
        graphics.Apply(new Graphics());
        applier.Forget();
        applier.Apply(options, graphics, inMenu: false);

        Assert.Equal(144, graphics.Screen.MaxFramesPerSecond);
        Assert.True(graphics.Screen.Vsync);
        Assert.Equal(0.75f, graphics.Screen.RenderScale);
    }

    [Fact]
    public void ReadLive_Keeps_The_Options_Without_A_Display()
    {
        var options = new ScreenOptions { resolutionWidth = 800 };

        Assert.Same(options, ScreenApplier.ReadLive(options, null));
    }

    [Fact]
    public void ReadLive_Takes_The_Mode_From_The_Display_And_Keeps_The_Size_It_Doesnt_Know()
    {
        var display = new GameDisplay();
        var options = new ScreenOptions { windowMode = WindowMode.Windowed, resolutionWidth = 800, resolutionHeight = 600, displayIndex = 2 };

        var live = ScreenApplier.ReadLive(options, display);

        Assert.Equal(display.Mode, live.windowMode);
        Assert.Equal(2, live.displayIndex);
        Assert.Equal(800, live.resolutionWidth);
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
