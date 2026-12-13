namespace Artmann.Options.Super;

/// <summary>Sizes of the plain controls.</summary>
public sealed record PlainOptionControlsSettings
{
    /// <summary>The width of a row.</summary>
    public float RowWidth { get; init; } = 560f;

    /// <summary>The width of the label column in a row.</summary>
    public float LabelWidth { get; init; } = 180f;

    /// <summary>The width of the value text beside a slider.</summary>
    public float ValueWidth { get; init; } = 64f;

    /// <summary>The height of the page under the tab bar.</summary>
    public float PageHeight { get; init; } = 360f;

    /// <summary>The space between rows.</summary>
    public float Spacing { get; init; } = 8f;
}
