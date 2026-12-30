namespace Artmann.Options;

/// <summary>What a window can be tuned with. Everything has a default.</summary>
public sealed record OptionsWindowSettings
{
    /// <summary>Turns a text key into the text shown. The default shows the key.</summary>
    public Func<string, string> Label { get; init; } = key => key;

    /// <summary>Whether a tab has a search bar unless it says otherwise.</summary>
    public bool Search { get; init; } = true;

    /// <summary>
    /// Whether the window has one search bar over its tabs, which finds rows in all of them, instead of one a tab.
    /// The tabs' own search flags are ignored then.
    /// </summary>
    public bool SharedSearch { get; init; }

    /// <summary>Whether a label matches a query (label, query). The default ignores case and looks anywhere in the label.</summary>
    public Func<string, string, bool> Matches { get; init; } =
        (label, query) => label.Contains(query, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether each change is stored at once, with no Apply needed.</summary>
    public bool ApplyImmediately { get; init; }

    /// <summary>How long a pending confirmation waits before it reverts, when the section doesn't say.</summary>
    public float ConfirmSeconds { get; init; } = 15f;

    /// <summary>The key of the search bar's hint.</summary>
    public string SearchKey { get; init; } = "Search";

    /// <summary>The key of the text shown when a shared search finds nothing.</summary>
    public string SearchEmptyKey { get; init; } = "No matches";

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
