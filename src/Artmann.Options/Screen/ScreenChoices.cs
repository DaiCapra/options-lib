namespace Artmann.Options;

/// <summary>
/// The resolution and display choices, and what to ask the window for, from an <see cref="IScreen"/>.
/// The sizes are the chosen monitor's. The size in use is listed even when the monitor doesn't, since a window can
/// be resized by hand. A resolution sizes a window or sets fullscreen's resolution: borderless fullscreen is always
/// the monitor's size.
/// </summary>
public static class ScreenChoices
{
    /// <summary>The monitor's sizes and the one in use, largest first.</summary>
    public static List<Choice<ScreenSize>> Resolutions(ScreenMonitor? monitor, ScreenSize? current)
    {
        var sizes = new HashSet<ScreenSize>(monitor?.Sizes ?? []);
        if (current is { } size)
        {
            sizes.Add(size);
        }

        return sizes
            .OrderByDescending(s => s.Width)
            .ThenByDescending(s => s.Height)
            .Select(s => new Choice<ScreenSize>(s, $"{s.Width}x{s.Height}"))
            .ToList();
    }

    /// <summary>
    /// One choice per monitor, valued by its index. The label function gets the index and the monitor; the default
    /// is "Display 1: Name".
    /// </summary>
    public static List<Choice<int>> Displays(IReadOnlyList<ScreenMonitor> monitors,
        Func<int, ScreenMonitor, string>? label = null)
    {
        label ??= (i, monitor) => $"Display {i + 1}: {monitor.Name}";
        return monitors
            .Select((monitor, i) => new Choice<int>(i, label(i, monitor)))
            .ToList();
    }

    /// <summary>The monitor the options name, or the nearest there is. Null without monitors.</summary>
    public static ScreenMonitor? Chosen(IReadOnlyList<ScreenMonitor> monitors, int index)
    {
        return monitors.Count == 0 ? null : monitors[Math.Clamp(index, 0, monitors.Count - 1)];
    }

    /// <summary>
    /// The resolution a row shows: the monitor's own size in borderless fullscreen, else the one picked, or in
    /// fullscreen the monitor's when none is. Null when neither is known.
    /// </summary>
    public static ScreenSize? Shown(ScreenOptions options, ScreenMonitor? monitor)
    {
        return options.windowMode switch
        {
            WindowMode.BorderlessFullscreen => monitor?.Size,
            WindowMode.Fullscreen => Picked(options) ?? monitor?.Size,
            _ => Picked(options),
        };
    }

    /// <summary>
    /// What the window is asked for. Borderless fullscreen takes no size, and no monitor is named when there are none.
    /// </summary>
    public static (WindowMode Mode, ScreenSize? Size, int? Monitor) Request(ScreenOptions options, int monitorCount)
    {
        var size = options.windowMode == WindowMode.BorderlessFullscreen ? null : Picked(options);
        int? monitor = monitorCount == 0 ? null : Math.Clamp(options.displayIndex, 0, monitorCount - 1);
        return (options.windowMode, size, monitor);
    }

    /// <summary>
    /// The request that takes the live window to the options, or null when it's there already or there's no live
    /// window. A size equal to the live one isn't asked for: the engine may take a window out of maximized to size it. A
    /// window without its title bar asks for windowed mode, which gives it one.
    /// </summary>
    public static (WindowMode Mode, ScreenSize? Size, int? Monitor)? Change(ScreenOptions options,
        WindowMode liveMode, ScreenSize? liveSize, int? liveMonitor, int monitorCount, bool liveFramed)
    {
        if (liveSize is null)
        {
            return null;
        }

        var (mode, size, monitor) = Request(options, monitorCount);
        if (mode == liveMode && size == liveSize)
        {
            size = null;
        }

        if (monitor == liveMonitor)
        {
            monitor = null;
        }

        var unchanged = mode == liveMode && size is null && monitor is null
            && (mode != WindowMode.Windowed || liveFramed);
        return unchanged ? null : (mode, size, monitor);
    }

    /// <summary>Takes the live window to the options, when <see cref="Change"/> asks for anything.</summary>
    public static void Apply(ScreenOptions options, IScreen screen)
    {
        if (Change(options, screen.Mode, screen.Size, screen.MonitorIndex, screen.Monitors.Count, screen.Framed)
            is { } change)
        {
            screen.SetMode(change.Mode, change.Size, change.Monitor);
        }
    }

    private static ScreenSize? Picked(ScreenOptions options)
    {
        return options is { resolutionWidth: > 0, resolutionHeight: > 0 }
            ? new ScreenSize(options.resolutionWidth, options.resolutionHeight)
            : null;
    }
}
