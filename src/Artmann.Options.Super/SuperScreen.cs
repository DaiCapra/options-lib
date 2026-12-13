using Super;
using EngineMode = global::Super.WindowMode;
using EngineSize = global::Super.WindowSize;

namespace Artmann.Options.Super;

/// <summary>
/// The screen options' view of a Super game: its window from <see cref="GameDisplay"/> and its frame settings from
/// <see cref="Graphics"/>. Ask for both in the game constructor.
/// </summary>
public sealed class SuperScreen : IScreen
{
    private readonly GameDisplay _display;
    private readonly Graphics _graphics;
    private IReadOnlyList<DisplayMonitor>? _engineMonitors;
    private IReadOnlyList<ScreenMonitor> _monitors = [];

    /// <summary>The window and the graphics settings of one game.</summary>
    public SuperScreen(GameDisplay display, Graphics graphics)
    {
        _display = display;
        _graphics = graphics;
    }

    /// <inheritdoc />
    public WindowMode Mode => _display.Mode switch
    {
        EngineMode.Windowed => WindowMode.Windowed,
        EngineMode.BorderlessFullscreen => WindowMode.BorderlessFullscreen,
        _ => WindowMode.Fullscreen,
    };

    /// <inheritdoc />
    public bool Framed => _display.Framed;

    /// <inheritdoc />
    public ScreenSize? Size => _display.Size is { } size ? new ScreenSize(size.Width, size.Height) : null;

    /// <inheritdoc />
    public int? MonitorIndex => _display.MonitorIndex;

    /// <inheritdoc />
    public IReadOnlyList<ScreenMonitor> Monitors
    {
        get
        {
            // Mapped again only when Super hands out a new list, so reading it each frame allocates nothing.
            if (!ReferenceEquals(_engineMonitors, _display.Monitors))
            {
                _engineMonitors = _display.Monitors;
                _monitors = _engineMonitors
                    .Select(monitor => new ScreenMonitor(
                        monitor.Name,
                        new ScreenSize(monitor.Area.Size.Width, monitor.Area.Size.Height),
                        monitor.Sizes.Select(size => new ScreenSize(size.Width, size.Height)).ToArray()))
                    .ToArray();
            }

            return _monitors;
        }
    }

    /// <inheritdoc />
    public void SetMode(WindowMode mode, ScreenSize? size = null, int? monitor = null)
    {
        var engineMode = mode switch
        {
            WindowMode.Windowed => EngineMode.Windowed,
            WindowMode.BorderlessFullscreen => EngineMode.BorderlessFullscreen,
            _ => EngineMode.Fullscreen,
        };
        _display.SetMode(engineMode, size is { } s ? new EngineSize(s.Width, s.Height) : null, monitor);
    }

    /// <inheritdoc />
    public bool VSync
    {
        get => _graphics.Screen.Vsync;
        set => _graphics.Screen.Vsync = value;
    }

    /// <inheritdoc />
    public int MaxFramesPerSecond
    {
        get => _graphics.Screen.MaxFramesPerSecond;
        set => _graphics.Screen.MaxFramesPerSecond = value;
    }

    /// <inheritdoc />
    public float RenderScale
    {
        get => _graphics.Screen.RenderScale;
        set => _graphics.Screen.RenderScale = value;
    }
}
