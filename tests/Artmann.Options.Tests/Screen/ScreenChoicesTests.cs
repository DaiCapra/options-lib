using Artmann.Options.Tests.Support;

namespace Artmann.Options.Tests.Screen;

public class ScreenChoicesTests
{
    private static readonly ScreenMonitor Monitor = FakeScreen.Panel;

    [Fact]
    public void Resolutions_Are_Listed_Largest_First_With_The_Size_In_Use()
    {
        var choices = ScreenChoices.Resolutions(Monitor, new ScreenSize(1500, 800));

        Assert.Equal(["1920x1080", "1600x900", "1500x800", "1280x720"], choices.Select(c => c.Label));
    }

    [Fact]
    public void Displays_Are_Numbered_From_One_With_Their_Names()
    {
        var choices = ScreenChoices.Displays([Monitor, Monitor with { Name = "Second" }]);

        Assert.Equal(["Display 1: Panel", "Display 2: Second"], choices.Select(c => c.Label));
        Assert.Equal([0, 1], choices.Select(c => c.Value));
    }

    [Fact]
    public void Displays_Use_The_Label_Function_Given()
    {
        var choices = ScreenChoices.Displays([Monitor], (i, monitor) => $"Skärm {i + 1} ({monitor.Name})");

        Assert.Equal(["Skärm 1 (Panel)"], choices.Select(c => c.Label));
    }

    [Fact]
    public void Fullscreen_Shows_The_Monitor_Size_And_Asks_For_No_Size()
    {
        var options = new ScreenOptions { windowMode = WindowMode.BorderlessFullscreen, resolutionWidth = 1280, resolutionHeight = 720 };

        Assert.Equal(new ScreenSize(1920, 1080), ScreenChoices.Shown(options, Monitor));
        Assert.Equal((WindowMode.BorderlessFullscreen, null, 0), ScreenChoices.Request(options, 1));
    }

    [Fact]
    public void Fullscreen_Asks_For_The_Picked_Resolution()
    {
        var options = new ScreenOptions { windowMode = WindowMode.Fullscreen, resolutionWidth = 1280, resolutionHeight = 720 };

        Assert.Equal(new ScreenSize(1280, 720), ScreenChoices.Shown(options, Monitor));
        Assert.Equal((WindowMode.Fullscreen, new ScreenSize(1280, 720), 0), ScreenChoices.Request(options, 1));
        Assert.Null(ScreenChoices.Change(options, WindowMode.Fullscreen, new ScreenSize(1280, 720), 0, 1, liveFramed: false));
    }

    [Fact]
    public void A_Window_Asks_For_The_Picked_Size_On_The_Picked_Display()
    {
        var options = new ScreenOptions { windowMode = WindowMode.Windowed, resolutionWidth = 1600, resolutionHeight = 900, displayIndex = 1 };

        Assert.Equal((WindowMode.Windowed, new ScreenSize(1600, 900), 1), ScreenChoices.Request(options, 2));
    }

    [Fact]
    public void A_Display_That_Is_Gone_Falls_Back_To_One_That_Is_There()
    {
        var options = new ScreenOptions { windowMode = WindowMode.Windowed, displayIndex = 3 };

        Assert.Equal((WindowMode.Windowed, null, 0), ScreenChoices.Request(options, 1));
        Assert.Equal((WindowMode.Windowed, null, null), ScreenChoices.Request(options, 0));
        Assert.Same(Monitor, ScreenChoices.Chosen([Monitor], 3));
        Assert.Null(ScreenChoices.Chosen([], 0));
    }

    [Fact]
    public void A_Window_Already_As_Wanted_Is_Left_Alone()
    {
        var options = new ScreenOptions { windowMode = WindowMode.Windowed, resolutionWidth = 1920, resolutionHeight = 1040 };

        Assert.Null(ScreenChoices.Change(options, WindowMode.Windowed, new ScreenSize(1920, 1040), 0, 1, liveFramed: true));
        Assert.Null(ScreenChoices.Change(options, WindowMode.Windowed, null, null, 0, liveFramed: true));
    }

    [Fact]
    public void Only_What_Differs_From_The_Live_Window_Is_Asked_For()
    {
        var options = new ScreenOptions { windowMode = WindowMode.Windowed, resolutionWidth = 1600, resolutionHeight = 900, displayIndex = 1 };

        Assert.Equal((WindowMode.Windowed, new ScreenSize(1600, 900), null),
            ScreenChoices.Change(options, WindowMode.Windowed, new ScreenSize(1920, 1040), 1, 2, liveFramed: true));
        Assert.Equal((WindowMode.Windowed, null, 1),
            ScreenChoices.Change(options, WindowMode.Windowed, new ScreenSize(1600, 900), 0, 2, liveFramed: true));
    }

    [Fact]
    public void A_Borderless_Window_Asks_For_Windowed_Mode_To_Get_Its_Title_Bar()
    {
        var options = new ScreenOptions { windowMode = WindowMode.Windowed, resolutionWidth = 1920, resolutionHeight = 1040 };

        Assert.Equal((WindowMode.Windowed, null, null),
            ScreenChoices.Change(options, WindowMode.Windowed, new ScreenSize(1920, 1040), 0, 1, liveFramed: false));
    }

    [Fact]
    public void Apply_Leaves_A_Screen_Without_A_Live_Window_Alone()
    {
        var screen = new FakeScreen();

        ScreenChoices.Apply(new ScreenOptions { windowMode = WindowMode.Windowed }, screen);

        Assert.Null(screen.Size);
        Assert.Empty(screen.Requests);
    }

    [Fact]
    public void Apply_Takes_The_Live_Window_To_The_Mode_Size_And_Monitor()
    {
        var screen = FakeScreen.Live();
        var options = new ScreenOptions { windowMode = WindowMode.Fullscreen, resolutionWidth = 1280, resolutionHeight = 720, displayIndex = 1 };

        ScreenChoices.Apply(options, screen);

        Assert.Equal((WindowMode.Fullscreen, new ScreenSize(1280, 720), 1), Assert.Single(screen.Requests));
        Assert.Equal(WindowMode.Fullscreen, screen.Mode);
        Assert.Equal(new ScreenSize(1280, 720), screen.Size);
        Assert.Equal(1, screen.MonitorIndex);
    }

    [Fact]
    public void Apply_Asks_Borderless_Fullscreen_For_No_Size()
    {
        var screen = FakeScreen.Live();
        var options = new ScreenOptions { windowMode = WindowMode.BorderlessFullscreen, resolutionWidth = 1280, resolutionHeight = 720 };

        ScreenChoices.Apply(options, screen);

        Assert.Equal((WindowMode.BorderlessFullscreen, null, null), Assert.Single(screen.Requests));
        Assert.Equal(FakeScreen.Panel.Size, screen.Size);
    }

    [Fact]
    public void Apply_Twice_Asks_Once()
    {
        var screen = FakeScreen.Live();
        var options = new ScreenOptions { windowMode = WindowMode.Windowed, resolutionWidth = 1280, resolutionHeight = 720 };

        ScreenChoices.Apply(options, screen);
        ScreenChoices.Apply(options, screen);

        Assert.Single(screen.Requests);
    }

    [Fact]
    public void Apply_Gives_A_Borderless_Window_Its_Title_Bar()
    {
        var screen = FakeScreen.Live();
        screen.Framed = false;
        var options = new ScreenOptions { windowMode = WindowMode.Windowed, resolutionWidth = 1600, resolutionHeight = 900 };

        ScreenChoices.Apply(options, screen);

        Assert.Equal((WindowMode.Windowed, null, null), Assert.Single(screen.Requests));
        Assert.True(screen.Framed);
    }

    [Fact]
    public void Apply_Names_No_Monitor_When_There_Are_None()
    {
        var screen = new FakeScreen { Size = new ScreenSize(800, 600), Mode = WindowMode.Fullscreen };

        ScreenChoices.Apply(new ScreenOptions { windowMode = WindowMode.Windowed, displayIndex = 2 }, screen);

        Assert.Equal((WindowMode.Windowed, null, null), Assert.Single(screen.Requests));
    }

    [Fact]
    public void The_Resolutions_Are_Those_Of_The_Chosen_Monitor_With_The_Size_In_Use()
    {
        var screen = FakeScreen.Live();
        var monitor = ScreenChoices.Chosen(screen.Monitors, 1);

        var choices = ScreenChoices.Resolutions(monitor, new ScreenSize(1500, 800));

        Assert.Equal(["2560x1440", "1920x1080", "1500x800"], choices.Select(c => c.Label));
    }

    [Fact]
    public void The_Display_Choices_Cover_Every_Monitor_Of_The_Screen()
    {
        var choices = ScreenChoices.Displays(FakeScreen.Live().Monitors);

        Assert.Equal(["Display 1: Panel", "Display 2: Second"], choices.Select(c => c.Label));
    }

    [Fact]
    public void The_Size_In_Use_Is_Listed_Without_A_Monitor()
    {
        Assert.Equal(["800x600"], ScreenChoices.Resolutions(null, new ScreenSize(800, 600)).Select(c => c.Label));
        Assert.Empty(ScreenChoices.Resolutions(null, null));
    }

    [Fact]
    public void Shown_Is_Null_When_Neither_A_Pick_Nor_A_Monitor_Is_Known()
    {
        Assert.Null(ScreenChoices.Shown(new ScreenOptions { windowMode = WindowMode.Windowed }, null));
        Assert.Null(ScreenChoices.Shown(new ScreenOptions { windowMode = WindowMode.Fullscreen }, null));
        Assert.Equal(new ScreenSize(1920, 1080), ScreenChoices.Shown(new ScreenOptions { windowMode = WindowMode.Fullscreen }, Monitor));
    }

    [Fact]
    public void The_Window_Modes_Keep_The_Numbers_Stored_In_Files()
    {
        Assert.Equal([0, 1, 2], new[] { WindowMode.Windowed, WindowMode.BorderlessFullscreen, WindowMode.Fullscreen }.Select(m => (int)m));
    }
}
