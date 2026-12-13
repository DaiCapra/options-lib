namespace Artmann.Options;

/// <summary>
/// Where a game's options are kept. <see cref="JsonOptionsFile{T}"/> keeps them in a JSON file; a test keeps them in
/// memory with <see cref="MemoryOptionsFile{T}"/>.
/// </summary>
public interface IOptionsFile<T>
    where T : class
{
    /// <summary>The stored options, or the defaults when nothing is stored or it can't be read.</summary>
    T Load();

    /// <summary>Stores <paramref name="value"/> now.</summary>
    void Save(T value);
}
