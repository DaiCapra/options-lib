namespace Artmann.Options;

/// <summary>
/// A game's options: the held set, working copies of it, and storing a changed one. <see cref="OptionsStore{T}"/>
/// is the implementation; the window takes this interface.
/// </summary>
public interface IOptionsStore<T>
    where T : class
{
    /// <summary>The options in use. Readers read this each time; <see cref="Apply"/> replaces it.</summary>
    T Current { get; }

    /// <summary>A copy of <see cref="Current"/> to edit without changing it.</summary>
    T Edit();

    /// <summary>A copy of any option set.</summary>
    T Copy(T value);

    /// <summary>Whether the two hold the same values.</summary>
    bool Same(T a, T b);

    /// <summary>Makes a copy of <paramref name="value"/> the current options, saves, and raises <see cref="Changed"/>.</summary>
    void Apply(T value);

    /// <summary>Saves <see cref="Current"/> after it was changed in place, and raises <see cref="Changed"/>.</summary>
    void Save();

    /// <summary>Raised after the current options changed, with the options before and after.</summary>
    event Action<T, T>? Changed;
}
