namespace Artmann.Options;

/// <summary>
/// A row as the window shows it: the row, its label and state, the working copy, and the callbacks that tell the
/// window about an edit. One context lives as long as its row, so its values are for the call that returned it.
/// </summary>
public sealed class RowContext<T>
    where T : class
{
    internal RowContext(OptionRow<T> row, Action changed, Action reset)
    {
        Row = row;
        Changed = changed;
        Reset = reset;
    }

    /// <summary>The row.</summary>
    public OptionRow<T> Row { get; }

    /// <summary>The working copy. Read the row's value from it and set the new one into it.</summary>
    public T Options { get; internal set; } = null!;

    /// <summary>The label text, after the label lookup.</summary>
    public string Label { get; internal set; } = "";

    /// <summary>Whether the row is turned off for the working copy.</summary>
    public bool Disabled { get; internal set; }

    /// <summary>Call after the working copy was edited: runs the row's preview and, if set, stores at once.</summary>
    public Action Changed { get; }

    /// <summary>Puts the row's default into the working copy, as a right click does. Does nothing for a disabled row.</summary>
    public Action Reset { get; }
}
