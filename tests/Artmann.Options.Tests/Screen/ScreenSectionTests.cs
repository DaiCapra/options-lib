using Artmann.Options.Tests.Window;
using Super;

namespace Artmann.Options.Tests.Screen;

public sealed class GameOptions
{
    public ScreenOptions screen { get; set; } = new();

    public bool other { get; set; }
}

public sealed class ScreenSectionTests
{
    private static OptionsStore<GameOptions> Store() => new(new MemoryOptionsFile<GameOptions>());

    // Stored options that match a fresh display, so opening the window reads nothing different from them.
    private static OptionsStore<GameOptions> StoreFor(GameDisplay display) => new(new MemoryOptionsFile<GameOptions>(
        new GameOptions { screen = new ScreenOptions { windowMode = display.Mode } }));

    private static ScreenSection<GameOptions> Section(
        GameDisplay? display = null,
        ScreenSectionSettings? settings = null,
        IOptionsStore<GameOptions>? store = null) =>
        new(o => o.screen, (o, s) => o.screen = s, () => display, settings, store);

    private static string[] Ids(ScreenSection<GameOptions> section) => section.Rows.Select(r => r.Id).ToArray();

    private static bool Disabled(ScreenSection<GameOptions> section, string id, GameOptions options) =>
        section.Rows.Single(r => r.Id == id).Disabled?.Invoke(options) ?? false;

    [Fact]
    public void All_Rows_Are_Present_With_The_Ids_The_Game_Uses()
    {
        Assert.Equal(
            ["WindowMode", "Resolution", "Display", "TargetFrameRate", "RenderScale", "VSync", "LimitMenuFps"],
            Ids(Section()));
        Assert.Equal("display", Section().Tab);
    }

    [Fact]
    public void Rows_Can_Be_Left_Out()
    {
        var section = Section(settings: new ScreenSectionSettings { Rows = ScreenRows.VSync | ScreenRows.WindowMode });

        Assert.Equal(["WindowMode", "VSync"], Ids(section));
    }

    [Fact]
    public void Resolution_Is_Disabled_In_Borderless()
    {
        var section = Section(new GameDisplay());
        var options = new GameOptions();

        options.screen.windowMode = WindowMode.BorderlessFullscreen;
        Assert.True(Disabled(section, "Resolution", options));
    }

    [Fact]
    public void Resolution_And_Display_Are_Disabled_Without_A_Monitor_To_List()
    {
        var options = new GameOptions { screen = new ScreenOptions { windowMode = WindowMode.Windowed } };

        foreach (var section in new[] { Section(), Section(new GameDisplay()) })
        {
            Assert.True(Disabled(section, "Resolution", options));
            Assert.True(Disabled(section, "Display", options));
            Assert.False(Disabled(section, "VSync", options));
        }
    }

    [Fact]
    public void Slider_Texts_Show_Unlimited_And_Percent()
    {
        var section = Section(settings: new ScreenSectionSettings { Label = k => "<" + k + ">" });
        var rate = (SliderRow<GameOptions>)section.Rows.Single(r => r.Id == "TargetFrameRate");
        var scale = (SliderRow<GameOptions>)section.Rows.Single(r => r.Id == "RenderScale");

        Assert.Equal("<settings-framerate-unlimited>", rate.FormatValue(0f));
        Assert.Equal("60 fps", rate.FormatValue(60f));
        Assert.Equal(250f, rate.Max);
        Assert.Equal("75%", scale.FormatValue(0.75f));
        Assert.Equal(0.5f, scale.Min);
        Assert.Equal(0.05f, scale.Step);
    }

    [Fact]
    public void Sliders_Round_What_They_Store()
    {
        var section = Section();
        var rate = (SliderRow<GameOptions>)section.Rows.Single(r => r.Id == "TargetFrameRate");
        var scale = (SliderRow<GameOptions>)section.Rows.Single(r => r.Id == "RenderScale");
        var options = new GameOptions();

        rate.Set(options, 59.6f);
        scale.Set(options, 0.731f);

        Assert.Equal(60, options.screen.targetFrameRate);
        Assert.Equal(0.75f, options.screen.renderScale, 3);
    }

    [Fact]
    public void ReadLive_Without_A_Window_Keeps_The_Values()
    {
        var options = new GameOptions { screen = new ScreenOptions { resolutionWidth = 800, resolutionHeight = 600 } };

        Section().ReadLive(options);

        Assert.Equal(800, options.screen.resolutionWidth);
    }

    [Fact]
    public void ReadLive_Takes_The_Window_Mode_Of_The_Live_Window()
    {
        var options = new GameOptions { screen = new ScreenOptions { windowMode = WindowMode.Fullscreen } };
        var display = new GameDisplay();

        Section(display).ReadLive(options);

        Assert.Equal(display.Mode, options.screen.windowMode);
    }

    private static OptionsWindow<GameOptions> Window(OptionsStore<GameOptions> store, GameDisplay? display = null) =>
        new OptionsWindow<GameOptions>(store).Section(Section(display, store: store));

    private static void ChangeMode(OptionsWindow<GameOptions> window) =>
        window.Options.screen.windowMode = WindowMode.Windowed;

    [Fact]
    public void A_Window_Mode_Change_Starts_A_Confirm()
    {
        var store = Store();
        var window = Window(store);

        ChangeMode(window);
        window.Apply();

        Assert.Equal("dialog-display-confirm-message", window.Confirm?.MessageKey);
        Assert.Equal(15f, window.Confirm!.SecondsLeft);
        Assert.Equal(WindowMode.Windowed, store.Current.screen.windowMode);
    }

    [Fact]
    public void A_Resolution_Change_Starts_A_Confirm_With_A_Live_Window()
    {
        var window = Window(Store(), new GameDisplay());

        window.Options.screen.resolutionWidth = 800;
        window.Options.screen.resolutionHeight = 600;
        window.Apply();

        Assert.NotNull(window.Confirm);
    }

    [Fact]
    public void Update_Past_The_Time_Reverts_The_Window_Mode_Only()
    {
        var store = Store();
        var window = Window(store);

        ChangeMode(window);
        window.Options.screen.vSync = true;
        window.Apply();
        window.Update(14f);
        Assert.NotNull(window.Confirm);
        window.Update(2f);

        Assert.Null(window.Confirm);
        Assert.Equal(WindowMode.BorderlessFullscreen, store.Current.screen.windowMode);
        Assert.True(store.Current.screen.vSync);
        Assert.Equal(WindowMode.BorderlessFullscreen, window.Options.screen.windowMode);
    }

    [Fact]
    public void A_Revert_Without_A_Store_Reverts_The_Applied_Options()
    {
        var store = Store();
        var window = new OptionsWindow<GameOptions>(store).Section(Section(null));

        ChangeMode(window);
        window.Apply();
        window.Update(16f);

        Assert.Equal(WindowMode.BorderlessFullscreen, store.Current.screen.windowMode);
    }

    [Fact]
    public void A_Revert_With_A_Store_Keeps_What_Was_Stored_Since()
    {
        var store = Store();
        var window = Window(store);

        ChangeMode(window);
        window.Apply();
        var later = store.Edit();
        later.other = true;
        store.Apply(later);
        window.Confirm!.Revert();

        Assert.True(store.Current.other);
        Assert.Equal(WindowMode.BorderlessFullscreen, store.Current.screen.windowMode);
    }

    [Fact]
    public void Keep_Keeps_The_Change()
    {
        var store = Store();
        var window = Window(store);

        ChangeMode(window);
        window.Apply();
        window.Confirm!.Keep();
        window.Update(60f);

        Assert.Null(window.Confirm);
        Assert.Equal(WindowMode.Windowed, store.Current.screen.windowMode);
    }

    [Fact]
    public void The_Confirm_Seconds_And_Key_Come_From_The_Settings()
    {
        var settings = new ScreenSectionSettings { ConfirmKey = "keep?", ConfirmSeconds = 5f };
        var store = Store();
        var window = new OptionsWindow<GameOptions>(store).Section(Section(settings: settings, store: store));

        ChangeMode(window);
        window.Apply();

        Assert.Equal("keep?", window.Confirm!.MessageKey);
        Assert.Equal(5f, window.Confirm.SecondsLeft);
    }

    [Fact]
    public void A_VSync_Only_Change_Starts_No_Confirm()
    {
        var display = new GameDisplay();
        var store = StoreFor(display);
        var window = Window(store, display);

        window.Options.screen.vSync = true;
        window.Apply();

        Assert.Null(window.Confirm);
        Assert.True(store.Current.screen.vSync);
    }

    [Fact]
    public void The_Small_Game_Draws_The_Section_Headless()
    {
        var display = new GameDisplay();
        var store = StoreFor(display);
        var window = new OptionsWindow<GameOptions>(store).Section(Section(display, store: store));
        using var run = ViewGame.Show(window.View);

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
        var window = new OptionsWindow<GameOptions>(Store()).Section(Section());
        using var run = ViewGame.Show(window.View);

        Assert.True(run.Element("Resolution").Disabled);
        Assert.True(run.Element("Display").Disabled);
    }
}
