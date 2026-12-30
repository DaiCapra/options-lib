namespace Artmann.Options;

/// <summary>
/// A setting described as data, not drawn. A game or another library adds a new kind by deriving a sealed record
/// from this. A view layer says how to draw it.
/// </summary>
/// <typeparam name="T">The game's options class.</typeparam>
/// <param name="Id">Becomes the id of the drawn control, so tests and the game find it by it.</param>
/// <param name="LabelKey">The text key of its label, which is also what a search matches.</param>
public abstract record OptionRow<T>(string Id, string LabelKey)
    where T : class
{
    /// <summary>Whether the row is turned off for these options. Null means never.</summary>
    public Func<T, bool>? Disabled { get; init; }

    /// <summary>Whether the row is left out for these options, from its tab and from searches. Null means never.</summary>
    public Func<T, bool>? Hidden { get; init; }
}

/// <summary>A row that right click can set back to its default. A new row kind opts in by implementing it.</summary>
public interface IResettableRow<T>
    where T : class
{
    /// <summary>Puts the row's default into these options.</summary>
    void Reset(T options);
}

/// <summary>A row that makes something show at once while it changes, such as a volume heard as it's dragged.</summary>
public interface IPreviewingRow<T>
    where T : class
{
    /// <summary>Shows what these options hold for the row. Called on each change, and with the stored options on Cancel.</summary>
    void Show(T options);
}

/// <summary>An on or off setting.</summary>
public sealed record ToggleRow<T>(string Id, string LabelKey, Func<T, bool> Get, Action<T, bool> Set, bool Default)
    : OptionRow<T>(Id, LabelKey), IResettableRow<T>
    where T : class
{
    /// <inheritdoc />
    public void Reset(T options) => Set(options, Default);
}

/// <summary>A number between two limits.</summary>
public sealed record SliderRow<T>(
    string Id,
    string LabelKey,
    Func<T, float> Get,
    Action<T, float> Set,
    float Min,
    float Max,
    float Default)
    : OptionRow<T>(Id, LabelKey), IResettableRow<T>, IPreviewingRow<T>
    where T : class
{
    /// <summary>What the value moves in. Zero, the default, moves smoothly.</summary>
    public float Step { get; init; }

    /// <summary>The text shown beside the slider for a value. Null shows the number.</summary>
    public Func<float, string>? Format { get; init; }

    /// <summary>Called with the value while it changes, and again with the stored value when the window is cancelled.</summary>
    public Action<float>? Preview { get; init; }

    /// <summary>The text beside the slider for a value.</summary>
    public string FormatValue(float value) =>
        Format is null ? value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : Format(value);

    /// <inheritdoc />
    public void Reset(T options) => Set(options, Default);

    /// <inheritdoc />
    public void Show(T options) => Preview?.Invoke(Get(options));
}

/// <summary>One choice from a list, which can depend on the other options.</summary>
public sealed record DropdownRow<T, TValue>(
    string Id,
    string LabelKey,
    Func<T, TValue> Get,
    Action<T, TValue> Set,
    Func<T, IReadOnlyList<Choice<TValue>>> Choices,
    TValue Default)
    : OptionRow<T>(Id, LabelKey), IResettableRow<T>, IDropdownRow<T>
    where T : class
{
    /// <summary>The default for these options, when it depends on them. Null uses <see cref="Default"/>.</summary>
    public Func<T, TValue>? DefaultOf { get; init; }

    /// <inheritdoc />
    public void Reset(T options) => Set(options, DefaultOf is null ? Default : DefaultOf(options));

    /// <inheritdoc />
    public TResult Accept<TResult>(IDropdownRowVisitor<T, TResult> visitor, RowContext<T> context) =>
        visitor.Visit(this, context);
}

/// <summary>Lets a view layer draw a dropdown without knowing its value type.</summary>
public interface IDropdownRow<T>
    where T : class
{
    /// <summary>Hands the row, with its real value type, to the visitor.</summary>
    TResult Accept<TResult>(IDropdownRowVisitor<T, TResult> visitor, RowContext<T> context);
}

/// <summary>Receives a dropdown row with its value type, from <see cref="IDropdownRow{T}.Accept{TResult}"/>.</summary>
public interface IDropdownRowVisitor<T, out TResult>
    where T : class
{
    /// <summary>Called with the row and its context.</summary>
    TResult Visit<TValue>(DropdownRow<T, TValue> row, RowContext<T> context);
}

/// <summary>A line of text.</summary>
public sealed record TextRow<T>(string Id, string LabelKey, Func<T, string> Get, Action<T, string> Set, string Default)
    : OptionRow<T>(Id, LabelKey), IResettableRow<T>
    where T : class
{
    /// <summary>The hint shown while the text is empty.</summary>
    public string Placeholder { get; init; } = "";

    /// <inheritdoc />
    public void Reset(T options) => Set(options, Default);
}
