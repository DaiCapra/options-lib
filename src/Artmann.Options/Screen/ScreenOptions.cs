namespace Artmann.Options;

/// <summary>
/// The window and frame options every game has. A game puts one in its own options class. Public fields, as
/// <see cref="JsonOptionsFile{T}"/> writes them.
/// </summary>
public sealed record ScreenOptions
{
    public WindowMode windowMode = WindowMode.BorderlessFullscreen;

    // A window's size, 0 until one is picked or read from the window, and the monitor it's on.
    public int resolutionWidth;
    public int resolutionHeight;
    public int displayIndex;

    // 0 means unlimited.
    public int targetFrameRate = 144;
    public bool vSync;

    // Caps the frame rate at the menu's rate outside a game.
    public bool limitMenuFps = true;

    // The scene's resolution against the window's, 0.5 to 1.
    public float renderScale = 1f;
}
