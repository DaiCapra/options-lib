namespace Artmann.Options;

/// <summary>
/// The live window and the frame settings of the engine a game runs on. A game implements it over its engine;
/// the screen options read and set the window through it.
/// </summary>
public interface IScreen
{
    /// <summary>The mode the window is in.</summary>
    WindowMode Mode { get; }

    /// <summary>Whether the window has a title bar and frame. A window opened without one has none until windowed mode is asked for.</summary>
    bool Framed { get; }

    /// <summary>The window's size, or null when there is no live window.</summary>
    ScreenSize? Size { get; }

    /// <summary>Where the window's monitor is in <see cref="Monitors"/>, or null without one.</summary>
    int? MonitorIndex { get; }

    /// <summary>The connected monitors, empty without a live window.</summary>
    IReadOnlyList<ScreenMonitor> Monitors { get; }

    /// <summary>
    /// Asks for a mode, for the window to take. A size resizes a window or sets fullscreen's resolution; a monitor
    /// is an index into <see cref="Monitors"/>. Null leaves that as it is.
    /// </summary>
    void SetMode(WindowMode mode, ScreenSize? size = null, int? monitor = null);

    /// <summary>Whether frames wait for the display.</summary>
    bool VSync { get; set; }

    /// <summary>The most frames drawn in a second, or 0 for no limit.</summary>
    int MaxFramesPerSecond { get; set; }

    /// <summary>How large the scene is drawn against the window, from 0.5 to 1 in the options.</summary>
    float RenderScale { get; set; }
}
