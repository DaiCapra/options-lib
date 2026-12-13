using Artmann.Options.Tests.Support;

namespace Artmann.Options.Tests.Screen;

public sealed class ScreenSectionTests
{
    private static OptionsStore<GameOptions> Store() => new(new MemoryOptionsFile<GameOptions>());

    // Stored options that match a fresh screen, so opening the window reads nothing different from them.
    private static OptionsStore<GameOptions> StoreFor(FakeScreen screen) => new(new MemoryOptionsFile<GameOptions>(
        new GameOptions { screen = new ScreenOptions { windowMode = screen.Mode } }));

    private static ScreenSection<GameOptions> Section(
        IScreen? screen = null,
        ScreenSectionSettings? settings = null,
        IOptionsStore<GameOptions>? store = null) =>
        new(o => o.screen, (o, s) => o.screen = s, () => screen, settings, store);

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
        var section = Section(new FakeScreen());
        var options = new GameOptions();

        options.screen.windowMode = WindowMode.BorderlessFullscreen;
        Assert.True(Disabled(section, "Resolution", options));
    }

    [Fact]
    public void Resolution_And_Display_Are_Disabled_Without_A_Monitor_To_List()
    {
        var options = new GameOptions { screen = new ScreenOptions { windowMode = WindowMode.Windowed } };

        foreach (var section in new[] { Section(), Section(new FakeScreen()) })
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
        var screen = new FakeScreen();

        Section(screen).ReadLive(options);

        Assert.Equal(screen.Mode, options.screen.windowMode);
    }

    private static OptionsWindow<GameOptions> Window(OptionsStore<GameOptions> store, IScreen? screen = null) =>
        new OptionsWindow<GameOptions>(store).Section(Section(screen, store: store));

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
        var window = Window(Store(), FakeScreen.Live());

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
        var screen = new FakeScreen();
        var store = StoreFor(screen);
        var window = Window(store, screen);

        window.Options.screen.vSync = true;
        window.Apply();

        Assert.Null(window.Confirm);
        Assert.True(store.Current.screen.vSync);
    }

    private static Choice<ScreenSize>[] Resolutions(ScreenSection<GameOptions> section, GameOptions options) =>
        ((DropdownRow<GameOptions, ScreenSize>)section.Rows.Single(r => r.Id == "Resolution")).Choices(options).ToArray();

    private static DropdownRow<GameOptions, ScreenSize> ResolutionRow(ScreenSection<GameOptions> section) =>
        (DropdownRow<GameOptions, ScreenSize>)section.Rows.Single(r => r.Id == "Resolution");

    private static GameOptions Windowed(int display = 0) => new()
    {
        screen = new ScreenOptions { windowMode = WindowMode.Windowed, displayIndex = display },
    };

    [Fact]
    public void Resolutions_Are_Those_Of_The_Chosen_Monitor()
    {
        var section = Section(FakeScreen.Live());

        Assert.Equal(["1920x1080", "1600x900", "1280x720"], Resolutions(section, Windowed()).Select(c => c.Label));
        Assert.Equal(["2560x1440", "1920x1080"], Resolutions(section, Windowed(display: 1)).Select(c => c.Label));
    }

    [Fact]
    public void A_Size_In_Use_That_The_Monitor_Does_Not_List_Is_Offered_Too()
    {
        var screen = FakeScreen.Live();
        screen.Size = new ScreenSize(1500, 800);
        var options = Windowed();
        options.screen.resolutionWidth = 1500;
        options.screen.resolutionHeight = 800;

        Assert.Contains("1500x800", Resolutions(Section(screen), options).Select(c => c.Label));
    }

    [Fact]
    public void The_Display_Choices_List_Every_Monitor()
    {
        var section = Section(FakeScreen.Live());
        var row = (DropdownRow<GameOptions, int>)section.Rows.Single(r => r.Id == "Display");

        Assert.Equal(["Display 1: Panel", "Display 2: Second"], row.Choices(Windowed()).Select(c => c.Label));
        Assert.Equal([0, 1], row.Choices(Windowed()).Select(c => c.Value));
    }

    [Fact]
    public void Resolution_And_Display_Are_Enabled_With_Monitors_In_A_Window()
    {
        var section = Section(FakeScreen.Live());
        var options = Windowed();

        Assert.False(Disabled(section, "Resolution", options));
        Assert.False(Disabled(section, "Display", options));
    }

    [Fact]
    public void Resolution_Is_Disabled_In_Borderless_Even_With_Monitors()
    {
        var section = Section(FakeScreen.Live());
        var options = Windowed();
        options.screen.windowMode = WindowMode.BorderlessFullscreen;

        Assert.True(Disabled(section, "Resolution", options));
        Assert.False(Disabled(section, "Display", options));
    }

    [Fact]
    public void Resolution_Shows_The_Pick_And_Stores_A_New_One()
    {
        var row = ResolutionRow(Section(FakeScreen.Live()));
        var options = Windowed();
        options.screen.resolutionWidth = 1600;
        options.screen.resolutionHeight = 900;

        Assert.Equal(new ScreenSize(1600, 900), row.Get(options));
        row.Set(options, new ScreenSize(1280, 720));

        Assert.Equal((1280, 720), (options.screen.resolutionWidth, options.screen.resolutionHeight));
    }

    [Fact]
    public void Resolution_Shows_The_Monitors_Size_In_Fullscreen_Until_One_Is_Picked()
    {
        var row = ResolutionRow(Section(FakeScreen.Live()));
        var options = Windowed();
        options.screen.windowMode = WindowMode.Fullscreen;

        Assert.Equal(new ScreenSize(1920, 1080), row.Get(options));
    }

    [Fact]
    public void Resolution_Reset_Keeps_What_Is_Stored()
    {
        var row = ResolutionRow(Section(FakeScreen.Live()));
        var options = Windowed();
        options.screen.resolutionWidth = 1280;
        options.screen.resolutionHeight = 720;

        row.Reset(options);

        Assert.Equal((1280, 720), (options.screen.resolutionWidth, options.screen.resolutionHeight));

        var nothing = Windowed();
        row.Reset(nothing);
        Assert.Equal((0, 0), (nothing.screen.resolutionWidth, nothing.screen.resolutionHeight));
    }

    [Fact]
    public void ReadLive_Takes_The_Size_And_Monitor_Of_The_Live_Window()
    {
        var screen = FakeScreen.Live();
        screen.MonitorIndex = 1;
        var options = new GameOptions();

        Section(screen).ReadLive(options);

        Assert.Equal(WindowMode.Windowed, options.screen.windowMode);
        Assert.Equal((1600, 900), (options.screen.resolutionWidth, options.screen.resolutionHeight));
        Assert.Equal(1, options.screen.displayIndex);
    }

    [Fact]
    public void Apply_Takes_The_Live_Window_To_The_Applied_Options()
    {
        var screen = FakeScreen.Live();
        var window = Window(Store(), screen);

        window.Options.screen.windowMode = WindowMode.Fullscreen;
        window.Options.screen.resolutionWidth = 1280;
        window.Options.screen.resolutionHeight = 720;
        window.Apply();

        Assert.Equal(WindowMode.Fullscreen, screen.Mode);
        Assert.Equal(new ScreenSize(1280, 720), screen.Size);
    }

    [Fact]
    public void A_Resolution_Change_Changes_The_Live_Window_And_Asks_To_Keep_It()
    {
        var screen = FakeScreen.Live();
        var window = Window(Store(), screen);

        window.Options.screen.resolutionWidth = 1280;
        window.Options.screen.resolutionHeight = 720;
        window.Apply();

        Assert.Equal(new ScreenSize(1280, 720), screen.Size);
        Assert.NotNull(window.Confirm);
    }

    [Fact]
    public void A_Resolution_Change_Goes_Back_On_The_Live_Window_When_The_Time_Runs_Out()
    {
        var screen = FakeScreen.Live();
        var store = Store();
        var window = Window(store, screen);
        window.Options.screen.resolutionWidth = 1280;
        window.Options.screen.resolutionHeight = 720;
        window.Apply();

        window.Update(14f);
        Assert.Equal(new ScreenSize(1280, 720), screen.Size);
        window.Update(2f);

        Assert.Null(window.Confirm);
        Assert.Equal(new ScreenSize(1600, 900), screen.Size);
        Assert.Equal((1600, 900), (store.Current.screen.resolutionWidth, store.Current.screen.resolutionHeight));
    }

    [Fact]
    public void A_Display_Change_Moves_The_Live_Window_And_Asks_To_Keep_It()
    {
        var screen = FakeScreen.Live();
        var window = Window(Store(), screen);

        window.Options.screen.displayIndex = 1;
        window.Apply();

        Assert.Equal(1, screen.MonitorIndex);
        Assert.Equal("dialog-display-confirm-message", window.Confirm?.MessageKey);
    }

    [Fact]
    public void A_Display_Change_Goes_Back_On_The_Live_Window_When_The_Time_Runs_Out()
    {
        var screen = FakeScreen.Live();
        var store = Store();
        var window = Window(store, screen);
        window.Options.screen.displayIndex = 1;
        window.Options.screen.vSync = true;
        window.Apply();

        window.Update(16f);

        Assert.Equal(0, screen.MonitorIndex);
        Assert.Equal(0, store.Current.screen.displayIndex);
        Assert.True(store.Current.screen.vSync);
    }

    [Fact]
    public void A_Kept_Display_Change_Stays_On_The_Live_Window()
    {
        var screen = FakeScreen.Live();
        var window = Window(Store(), screen);
        window.Options.screen.displayIndex = 1;
        window.Apply();

        window.Confirm!.Keep();
        window.Update(60f);

        Assert.Equal(1, screen.MonitorIndex);
        Assert.Null(window.Confirm);
    }

    [Fact]
    public void A_Window_Mode_Change_Goes_Back_On_The_Live_Window_When_The_Time_Runs_Out()
    {
        var screen = FakeScreen.Live();
        var window = Window(Store(), screen);
        window.Options.screen.windowMode = WindowMode.BorderlessFullscreen;
        window.Apply();
        Assert.Equal(WindowMode.BorderlessFullscreen, screen.Mode);

        window.Update(16f);

        Assert.Equal(WindowMode.Windowed, screen.Mode);
        Assert.Equal(new ScreenSize(1600, 900), screen.Size);
    }
}
