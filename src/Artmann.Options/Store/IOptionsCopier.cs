namespace Artmann.Options;

/// <summary>
/// Copies and compares option sets, for the working copy a window edits. The default,
/// <see cref="JsonOptionsCopier{T}"/>, goes through JSON, so a game writes neither by hand.
/// </summary>
public interface IOptionsCopier<T>
    where T : class
{
    /// <summary>A copy that shares nothing with <paramref name="value"/>, lists included.</summary>
    T Copy(T value);

    /// <summary>Whether the two hold the same values.</summary>
    bool Same(T a, T b);
}
