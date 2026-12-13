namespace Artmann.Options.Tests.Support;

/// <summary>A window and frame settings in memory. It takes what it is asked for at once and keeps a list of the requests.</summary>
public sealed class FakeScreen : IScreen
{
    public static readonly ScreenMonitor Panel = new(
        "Panel",
        new ScreenSize(1920, 1080),
        [new ScreenSize(1280, 720), new ScreenSize(1600, 900), new ScreenSize(1920, 1080)]);

    public static readonly ScreenMonitor Second = new(
        "Second",
        new ScreenSize(2560, 1440),
        [new ScreenSize(1920, 1080), new ScreenSize(2560, 1440)]);

    public List<(WindowMode Mode, ScreenSize? Size, int? Monitor)> Requests { get; } = [];

    public WindowMode Mode { get; set; } = WindowMode.Windowed;

    public bool Framed { get; set; } = true;

    public ScreenSize? Size { get; set; }

    public int? MonitorIndex { get; set; }

    public IReadOnlyList<ScreenMonitor> Monitors { get; set; } = [];

    public bool VSync { get; set; }

    public int MaxFramesPerSecond { get; set; }

    public float RenderScale { get; set; } = 1f;

    /// <summary>A framed 1600x900 window on the first of two monitors.</summary>
    public static FakeScreen Live() => new()
    {
        Size = new ScreenSize(1600, 900),
        MonitorIndex = 0,
        Monitors = [Panel, Second],
    };

    public void SetMode(WindowMode mode, ScreenSize? size = null, int? monitor = null)
    {
        Requests.Add((mode, size, monitor));
        Mode = mode;
        Framed = mode == WindowMode.Windowed;
        MonitorIndex = monitor ?? MonitorIndex;
        Size = mode == WindowMode.BorderlessFullscreen
            ? Monitors.Count > 0 ? Monitors[MonitorIndex ?? 0].Size : Size
            : size ?? Size;
    }
}
