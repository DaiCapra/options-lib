namespace Artmann.Options;

/// <summary>Short ways to describe the rows of a window.</summary>
public static class Row
{
    /// <summary>An on or off setting.</summary>
    public static ToggleRow<T> Toggle<T>(string id, string labelKey, Func<T, bool> get, Action<T, bool> set, bool @default = false)
        where T : class =>
        new(id, labelKey, get, set, @default);

    /// <summary>A number from <paramref name="min"/> to <paramref name="max"/>. Without a default, right click goes to the minimum.</summary>
    public static SliderRow<T> Slider<T>(
        string id,
        string labelKey,
        Func<T, float> get,
        Action<T, float> set,
        float min,
        float max,
        float? @default = null,
        float step = 0f,
        Func<float, string>? format = null,
        Action<float>? preview = null)
        where T : class =>
        new(id, labelKey, get, set, min, max, @default ?? min) { Step = step, Format = format, Preview = preview };

    /// <summary>
    /// One choice from a list that can depend on the other options. A <paramref name="defaultOf"/> gives a default that
    /// depends on them too, and wins over <paramref name="default"/>.
    /// </summary>
    public static DropdownRow<T, TValue> Dropdown<T, TValue>(
        string id,
        string labelKey,
        Func<T, TValue> get,
        Action<T, TValue> set,
        Func<T, IReadOnlyList<Choice<TValue>>> choices,
        TValue @default,
        Func<T, TValue>? defaultOf = null)
        where T : class =>
        new(id, labelKey, get, set, choices, @default) { DefaultOf = defaultOf };

    /// <summary>One choice from a fixed list.</summary>
    public static DropdownRow<T, TValue> Dropdown<T, TValue>(
        string id,
        string labelKey,
        Func<T, TValue> get,
        Action<T, TValue> set,
        IReadOnlyList<Choice<TValue>> choices,
        TValue @default,
        Func<T, TValue>? defaultOf = null)
        where T : class =>
        new(id, labelKey, get, set, _ => choices, @default) { DefaultOf = defaultOf };

    /// <summary>A line of text.</summary>
    public static TextRow<T> Text<T>(
        string id,
        string labelKey,
        Func<T, string> get,
        Action<T, string> set,
        string placeholder = "",
        string @default = "")
        where T : class =>
        new(id, labelKey, get, set, @default) { Placeholder = placeholder };
}
