namespace Artmann.Options;

/// <summary>A monitor the window can be shown on.</summary>
/// <param name="Name">The system's name for it. Two monitors of the same model can share a name.</param>
/// <param name="Size">Its current size.</param>
/// <param name="Sizes">The sizes it supports.</param>
public sealed record ScreenMonitor(string Name, ScreenSize Size, IReadOnlyList<ScreenSize> Sizes);
