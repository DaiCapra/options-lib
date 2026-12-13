namespace Artmann.Options;

/// <summary>What a window can be tuned with. Everything has a default.</summary>
public sealed record OptionsWindowSettings
{
    /// <summary>Turns a text key into the text shown. The default shows the key.</summary>
    public Func<string, string> Label { get; init; } = key => key;

    /// <summary>Whether a tab has a search bar unless it says otherwise.</summary>
    public bool Search { get; init; } = true;

    /// <summary>Whether a label matches a query (label, query). The default ignores case and looks anywhere in the label.</summary>
    public Func<string, string, bool> Matches { get; init; } =
        (label, query) => label.Contains(query, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether each change is stored at once, with no Apply needed.</summary>
    public bool ApplyImmediately { get; init; }

    /// <summary>How long a pending confirmation waits before it reverts, when the section doesn't say.</summary>
    public float ConfirmSeconds { get; init; } = 15f;

    /// <summary>The key of the search bar's hint.</summary>
    public string SearchKey { get; init; } = "Search";

    /// <summary>The key of the Apply button.</summary>
    public string ApplyKey { get; init; } = "Apply";

    /// <summary>The key of the Ok button.</summary>
    public string OkKey { get; init; } = "Ok";

    /// <summary>The key of the Cancel button.</summary>
    public string CancelKey { get; init; } = "Cancel";

    /// <summary>The key of the button that keeps a change.</summary>
    public string KeepKey { get; init; } = "Keep";

    /// <summary>The key of the button that reverts a change.</summary>
    public string RevertKey { get; init; } = "Revert";
}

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
