using Super;

namespace Artmann.Options;

/// <summary>
/// Sets the window, frame cap, VSync and render scale from <see cref="ScreenOptions"/>. Each is set only when it
/// changes, so a value set elsewhere (a graphics file, a command line flag) stays until the player moves it.
/// </summary>
public sealed class ScreenApplier
{
    private (bool VSync, int MaxFramesPerSecond)? _frame;
    private float _renderScale = 1f;

    /// <summary>The frame rate cap in the menu when the options limit it. Never raises a lower chosen rate.</summary>
    public int MenuFrameRate { get; set; } = 60;

    /// <summary>
    /// The window as the options say. The game decides whether to call it, such as only once the player has
    /// chosen a window, so a first launch keeps the window it opened with.
    /// </summary>
    public void RestoreWindow(ScreenOptions options, GameDisplay display)
    {
        ScreenChoices.Apply(options, display);
    }

    /// <summary>Sets VSync, the frame cap and the render scale where they differ from what was last set.</summary>
    public void Apply(ScreenOptions options, Graphics graphics, bool inMenu)
    {
        var menuCapped = inMenu && options.limitMenuFps;
        var maxFramesPerSecond = menuCapped && (options.targetFrameRate == 0 || options.targetFrameRate > MenuFrameRate)
            ? MenuFrameRate
            : options.targetFrameRate;
        var frame = (options.vSync, maxFramesPerSecond);
        if (frame != _frame)
        {
            _frame = frame;
            graphics.Screen.Vsync = options.vSync;
            graphics.Screen.MaxFramesPerSecond = maxFramesPerSecond;
        }

        var scale = Math.Clamp(options.renderScale, 0.5f, 1f);
        if (scale != _renderScale)
        {
            _renderScale = scale;
            graphics.Screen.RenderScale = scale;
        }
    }

    /// <summary>
    /// A reload of the graphics settings sets the file's values over the player's, so the next Apply sets them
    /// again. The render scale goes back to how it starts: the player's, unless it's 1 and the file's stays.
    /// </summary>
    public void Forget()
    {
        _frame = null;
        _renderScale = 1f;
    }

    /// <summary>
    /// What the window is doing now over the stored options, which can differ when the window was resized. In
    /// borderless fullscreen the window's size is the monitor's, so the stored size is kept.
    /// </summary>
    public static ScreenOptions ReadLive(ScreenOptions options, GameDisplay? display)
    {
        var live = options;
        if (display is not null)
        {
            live = live with { windowMode = display.Mode, displayIndex = display.MonitorIndex ?? live.displayIndex };
            if (display.Mode != WindowMode.BorderlessFullscreen && display.Size is { } size)
            {
                live = live with { resolutionWidth = size.Width, resolutionHeight = size.Height };
            }
        }

        return live;
    }

    /// <summary>Whether the window mode, resolution or display differ: the kind of change that asks to be kept.</summary>
    public static bool WindowChanged(ScreenOptions previous, ScreenOptions next)
    {
        return previous.windowMode != next.windowMode
            || previous.resolutionWidth != next.resolutionWidth
            || previous.resolutionHeight != next.resolutionHeight
            || previous.displayIndex != next.displayIndex;
    }

    /// <summary>
    /// The options with only the window fields (mode, resolution, display) taken from another set: how a
    /// declined display change goes back while everything else stays.
    /// </summary>
    public static ScreenOptions WithWindowOf(ScreenOptions options, ScreenOptions window)
    {
        return options with
        {
            windowMode = window.windowMode,
            resolutionWidth = window.resolutionWidth,
            resolutionHeight = window.resolutionHeight,
            displayIndex = window.displayIndex,
        };
    }
}
