using Super;

namespace Artmann.Options;

/// <summary>Which screen rows a <see cref="ScreenSection{T}"/> shows.</summary>
[Flags]
public enum ScreenRows
{
    /// <summary>No rows.</summary>
    None = 0,

    /// <summary>Fullscreen, borderless fullscreen or windowed.</summary>
    WindowMode = 1,

    /// <summary>The window's size.</summary>
    Resolution = 2,

    /// <summary>The monitor the window is on.</summary>
    Display = 4,

    /// <summary>The frame rate cap.</summary>
    FrameRate = 8,

    /// <summary>The scene's resolution against the window's.</summary>
    RenderScale = 16,

    /// <summary>VSync.</summary>
    VSync = 32,

    /// <summary>Capping the frame rate in the menu.</summary>
    LimitMenuFps = 64,

    /// <summary>Every row.</summary>
    All = WindowMode | Resolution | Display | FrameRate | RenderScale | VSync | LimitMenuFps,
}

/// <summary>The text keys, ranges and rows of a <see cref="ScreenSection{T}"/>. Everything has a default.</summary>
public sealed record ScreenSectionSettings
{
    /// <summary>Which rows to show.</summary>
    public ScreenRows Rows { get; init; } = ScreenRows.All;

    /// <summary>Turns the key of a shown choice, such as a window mode, into text. The default shows the key.</summary>
    public Func<string, string> Label { get; init; } = key => key;

    /// <summary>The label key of the window mode row.</summary>
    public string WindowModeKey { get; init; } = "settings-window";

    /// <summary>The label key of the resolution row.</summary>
    public string ResolutionKey { get; init; } = "settings-resolution";

    /// <summary>The label key of the display row.</summary>
    public string DisplayKey { get; init; } = "settings-display";

    /// <summary>The label key of the frame rate row.</summary>
    public string FrameRateKey { get; init; } = "settings-framerate";

    /// <summary>The label key of the render scale row.</summary>
    public string RenderScaleKey { get; init; } = "settings-render-scale";

    /// <summary>The label key of the VSync row.</summary>
    public string VSyncKey { get; init; } = "settings-vsync";

    /// <summary>The label key of the menu frame cap row.</summary>
    public string LimitMenuFpsKey { get; init; } = "settings-limit-menu-fps";

    /// <summary>The choice key of fullscreen.</summary>
    public string FullscreenKey { get; init; } = "setting-value-fullscreen";

    /// <summary>The choice key of borderless fullscreen.</summary>
    public string BorderlessKey { get; init; } = "setting-value-borderless";

    /// <summary>The choice key of a window.</summary>
    public string WindowedKey { get; init; } = "setting-value-windowed";

    /// <summary>The key of the text shown for a frame rate of 0.</summary>
    public string UnlimitedKey { get; init; } = "settings-framerate-unlimited";

    /// <summary>The key of the question to keep a changed window.</summary>
    public string ConfirmKey { get; init; } = "dialog-display-confirm-message";

    /// <summary>Seconds until a changed window reverts by itself.</summary>
    public float ConfirmSeconds { get; init; } = 15f;

    /// <summary>The highest frame rate cap.</summary>
    public float FrameRateMax { get; init; } = 250f;

    /// <summary>The lowest render scale.</summary>
    public float RenderScaleMin { get; init; } = 0.5f;

    /// <summary>The highest render scale.</summary>
    public float RenderScaleMax { get; init; } = 1f;

    /// <summary>What the render scale moves in.</summary>
    public float RenderScaleStep { get; init; } = 0.05f;
}

/// <summary>
/// The window, frame rate, render scale and VSync options as a section of an options window. A window change is
/// applied to the live window on Apply and asks to be kept. VSync, the frame cap and the render scale are only
/// stored: <see cref="ScreenApplier"/> sets them from the stored options.
/// </summary>
public sealed class ScreenSection<T> : IOptionsSection<T>
    where T : class
{
    private readonly Func<T, ScreenOptions> _get;
    private readonly Action<T, ScreenOptions> _set;
    private readonly Func<GameDisplay?> _display;
    private readonly IOptionsStore<T>? _store;
    private readonly ScreenSectionSettings _settings;

    /// <summary>
    /// A section over the screen options inside the game's options. <paramref name="display"/> gives the live window,
    /// or null for none: then values are kept but not applied. With a <paramref name="store"/>, a revert starts from
    /// the options stored by then, so changes made since stay.
    /// </summary>
    public ScreenSection(
        Func<T, ScreenOptions> get,
        Action<T, ScreenOptions> set,
        Func<GameDisplay?> display,
        ScreenSectionSettings? settings = null,
        IOptionsStore<T>? store = null)
    {
        _get = get;
        _set = set;
        _display = display;
        _store = store;
        _settings = settings ?? new ScreenSectionSettings();
        Rows = BuildRows();
    }

    /// <summary>The tab the rows go in.</summary>
    public string Tab { get; set; } = "display";

    /// <inheritdoc />
    public IReadOnlyList<OptionRow<T>> Rows { get; }

    /// <inheritdoc />
    public void ReadLive(T options)
    {
        _set(options, ScreenApplier.ReadLive(_get(options), _display()));
    }

    /// <inheritdoc />
    public PendingConfirm<T>? Applied(T previous, T applied)
    {
        if (_display() is { } display)
        {
            ScreenChoices.Apply(_get(applied), display);
        }

        if (!ScreenApplier.WindowChanged(_get(previous), _get(applied)))
        {
            return null;
        }

        var before = _get(previous);
        return new PendingConfirm<T>(_settings.ConfirmKey, _settings.ConfirmSeconds, () => Revert(applied, before));
    }

    // Only the window fields go back; what else was applied stays.
    private T Revert(T applied, ScreenOptions before)
    {
        var back = _store?.Edit() ?? applied;
        _set(back, ScreenApplier.WithWindowOf(_get(back), before));
        if (_display() is { } display)
        {
            ScreenChoices.Apply(_get(back), display);
        }

        return back;
    }

    private DisplayMonitor? MonitorOf(T options) =>
        ScreenChoices.Chosen(_display()?.Monitors ?? [], _get(options).displayIndex);

    private List<OptionRow<T>> BuildRows()
    {
        var s = _settings;
        var defaults = new ScreenOptions();
        var rows = new List<OptionRow<T>>();

        if (s.Rows.HasFlag(ScreenRows.WindowMode))
        {
            rows.Add(Row.Dropdown<T, WindowMode>("WindowMode", s.WindowModeKey,
                o => _get(o).windowMode,
                (o, v) => _get(o).windowMode = v,
                _ =>
                [
                    new Choice<WindowMode>(WindowMode.Fullscreen, s.Label(s.FullscreenKey)),
                    new Choice<WindowMode>(WindowMode.BorderlessFullscreen, s.Label(s.BorderlessKey)),
                    new Choice<WindowMode>(WindowMode.Windowed, s.Label(s.WindowedKey)),
                ],
                defaults.windowMode));
        }

        if (s.Rows.HasFlag(ScreenRows.Resolution))
        {
            // A custom row, as its right click default is whatever size is shown, which changes nothing.
            rows.Add(new CustomRow<T>("Resolution", s.ResolutionKey, ResolutionRow)
            {
                Disabled = o => MonitorOf(o) is null || _get(o).windowMode == WindowMode.BorderlessFullscreen,
            });
        }

        if (s.Rows.HasFlag(ScreenRows.Display))
        {
            rows.Add(new DropdownRow<T, int>("Display", s.DisplayKey,
                o => _get(o).displayIndex,
                (o, v) => _get(o).displayIndex = v,
                _ => ScreenChoices.Displays(_display()?.Monitors ?? []),
                defaults.displayIndex)
            {
                Disabled = _ => (_display()?.Monitors.Count ?? 0) == 0,
            });
        }

        if (s.Rows.HasFlag(ScreenRows.FrameRate))
        {
            rows.Add(Row.Slider<T>("TargetFrameRate", s.FrameRateKey,
                o => _get(o).targetFrameRate,
                (o, v) => _get(o).targetFrameRate = (int)Math.Round(v),
                0f, s.FrameRateMax, defaults.targetFrameRate, step: 1f,
                format: v => v == 0f ? s.Label(s.UnlimitedKey) : $"{Math.Round(v)} fps"));
        }

        if (s.Rows.HasFlag(ScreenRows.RenderScale))
        {
            rows.Add(Row.Slider<T>("RenderScale", s.RenderScaleKey,
                o => _get(o).renderScale,
                (o, v) => _get(o).renderScale = MathF.Round(v / s.RenderScaleStep) * s.RenderScaleStep,
                s.RenderScaleMin, s.RenderScaleMax, defaults.renderScale, step: s.RenderScaleStep,
                format: v => $"{Math.Round(v * 100f)}%"));
        }

        if (s.Rows.HasFlag(ScreenRows.VSync))
        {
            rows.Add(Row.Toggle<T>("VSync", s.VSyncKey, o => _get(o).vSync, (o, v) => _get(o).vSync = v, defaults.vSync));
        }

        if (s.Rows.HasFlag(ScreenRows.LimitMenuFps))
        {
            rows.Add(Row.Toggle<T>("LimitMenuFps", s.LimitMenuFpsKey,
                o => _get(o).limitMenuFps, (o, v) => _get(o).limitMenuFps = v, defaults.limitMenuFps));
        }

        return rows;
    }

    private Super.Ui.UiView ResolutionRow(RowContext<T> c)
    {
        var screen = _get(c.Options);
        var shown = ScreenChoices.Shown(screen, MonitorOf(c.Options));
        return c.Controls.Dropdown(new DropdownControl<WindowSize>(
            "Resolution",
            c.Label,
            c.Disabled,
            shown ?? default,
            ScreenChoices.Resolutions(MonitorOf(c.Options), shown),
            size =>
            {
                screen.resolutionWidth = size.Width;
                screen.resolutionHeight = size.Height;
                c.Changed();
            },
            () => { }));
    }
}
