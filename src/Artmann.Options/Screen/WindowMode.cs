namespace Artmann.Options;

/// <summary>
/// How the game's window is displayed. The members and their order are stored as numbers in options files, so
/// they don't change.
/// </summary>
public enum WindowMode
{
    /// <summary>A window with a title bar and frame.</summary>
    Windowed,

    /// <summary>Covers the monitor at the desktop's size, so switching to other windows is quick.</summary>
    BorderlessFullscreen,

    /// <summary>Covers the monitor and switches it to the size asked for.</summary>
    Fullscreen,
}
