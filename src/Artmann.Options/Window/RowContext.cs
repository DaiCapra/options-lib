namespace Artmann.Options;

/// <summary>
/// What a row's drawer is given: the working copy, the row's label and state, and the callbacks that tell the
/// window about an edit. One context lives as long as its row, so its values are for the frame being drawn.
/// </summary>
public sealed class RowContext<T>
    where T : class
{
    internal RowContext(IOptionControls controls, Action changed, Action reset)
    {
        Controls = controls;
        Changed = changed;
        Reset = reset;
    }

    /// <summary>The window's controls, for a drawer that builds on the stock row looks.</summary>
    public IOptionControls Controls { get; }

    /// <summary>The working copy. Read the row's value from it and set the new one into it.</summary>
    public T Options { get; internal set; } = null!;

    /// <summary>The label text, after the label lookup.</summary>
    public string Label { get; internal set; } = "";

    /// <summary>Whether the row is turned off for the working copy.</summary>
    public bool Disabled { get; internal set; }

    /// <summary>Call after the working copy was edited: runs the row's preview and, if set, stores at once.</summary>
    public Action Changed { get; }

    /// <summary>Puts the row's default into the working copy, as a right click does.</summary>
    public Action Reset { get; }
}
