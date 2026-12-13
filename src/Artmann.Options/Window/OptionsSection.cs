namespace Artmann.Options;

/// <summary>
/// A question asked after an Apply that can be undone, such as "keep this display?". If nobody keeps it in time, the
/// window applies what <see cref="Revert"/> returns.
/// </summary>
/// <param name="MessageKey">The text key of the question.</param>
/// <param name="Seconds">How long until it reverts by itself. Zero or less uses the window's default.</param>
/// <param name="Revert">Gives the options to go back to. The window stores them.</param>
public sealed record PendingConfirm<T>(string MessageKey, float Seconds, Func<T> Revert)
    where T : class
{
    /// <summary>Called when the change is kept.</summary>
    public Action? Keep { get; init; }
}

/// <summary>
/// What one area of options needs, so a game or another library can add an area: its rows and what to do as the
/// window opens, applies and cancels. Every hook has a default that does nothing.
/// </summary>
public interface IOptionsSection<T>
    where T : class
{
    /// <summary>The tab its rows go in. The tab is made if the window has none of that name.</summary>
    string Tab { get; }

    /// <summary>The rows, in order.</summary>
    IReadOnlyList<OptionRow<T>> Rows { get; }

    /// <summary>Runs as the window opens, to put live values, such as the window's real size, into the working copy.</summary>
    void ReadLive(T options)
    {
    }

    /// <summary>Runs after an Apply with the options before and after. It can ask for a confirmation by returning one.</summary>
    PendingConfirm<T>? Applied(T previous, T applied) => null;

    /// <summary>Runs on Cancel, to undo what was previewed outside the rows. It gets the stored options.</summary>
    void Cancel(T stored)
    {
    }
}

/// <summary>An <see cref="IOptionsSection{T}"/> made from functions, for a section that needs no class of its own.</summary>
public sealed class OptionsSection<T> : IOptionsSection<T>
    where T : class
{
    /// <summary>A section whose rows go in this tab.</summary>
    public OptionsSection(string tab, params OptionRow<T>[] rows)
    {
        Tab = tab;
        Rows = rows;
    }

    /// <inheritdoc />
    public string Tab { get; }

    /// <inheritdoc />
    public IReadOnlyList<OptionRow<T>> Rows { get; }

    /// <summary>Runs as the window opens. See <see cref="IOptionsSection{T}.ReadLive"/>.</summary>
    public Action<T>? OnOpen { get; init; }

    /// <summary>Runs after an Apply. See <see cref="IOptionsSection{T}.Applied"/>.</summary>
    public Func<T, T, PendingConfirm<T>?>? OnApplied { get; init; }

    /// <summary>Runs on Cancel. See <see cref="IOptionsSection{T}.Cancel"/>.</summary>
    public Action<T>? OnCancel { get; init; }

    void IOptionsSection<T>.ReadLive(T options) => OnOpen?.Invoke(options);

    PendingConfirm<T>? IOptionsSection<T>.Applied(T previous, T applied) => OnApplied?.Invoke(previous, applied);

    void IOptionsSection<T>.Cancel(T stored) => OnCancel?.Invoke(stored);
}

/// <summary>A button of a tab, shown beside Apply, Ok and Cancel while the tab is open.</summary>
/// <param name="Id">The button's view id.</param>
/// <param name="LabelKey">The text key of its label.</param>
/// <param name="Click">What it does.</param>
public sealed record TabButton(string Id, string LabelKey, Action Click)
{
    /// <summary>Whether it can be pressed. Null means always.</summary>
    public Func<bool>? Enabled { get; init; }
}

/// <summary>A pending confirmation as the window holds it, for a game with its own dialog.</summary>
public sealed class ActiveConfirm
{
    private readonly Action _keep;
    private readonly Action _revert;

    internal ActiveConfirm(string messageKey, float seconds, Action keep, Action revert)
    {
        MessageKey = messageKey;
        SecondsLeft = seconds;
        _keep = keep;
        _revert = revert;
    }

    /// <summary>The text key of the question.</summary>
    public string MessageKey { get; }

    /// <summary>Seconds until it reverts by itself.</summary>
    public float SecondsLeft { get; internal set; }

    /// <summary>Keeps the change.</summary>
    public void Keep() => _keep();

    /// <summary>Goes back now.</summary>
    public void Revert() => _revert();
}
