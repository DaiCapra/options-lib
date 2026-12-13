namespace Artmann.Options;

/// <summary>Keeps options in memory, for tests and games with nothing to store.</summary>
public sealed class MemoryOptionsFile<T> : IOptionsFile<T>
    where T : class, new()
{
    private readonly JsonOptionsCopier<T> _copier = new();
    private T? _stored;

    /// <summary>Starts empty, or holding <paramref name="start"/>.</summary>
    public MemoryOptionsFile(T? start = null)
    {
        _stored = start == null ? null : _copier.Copy(start);
    }

    /// <summary>How many times <see cref="Save"/> was called.</summary>
    public int SaveCount { get; private set; }

    /// <inheritdoc />
    public T Load()
    {
        return _stored == null ? new T() : _copier.Copy(_stored);
    }

    /// <inheritdoc />
    public void Save(T value)
    {
        // A copy, so changing the object later doesn't change what was written.
        _stored = _copier.Copy(value);
        SaveCount++;
    }
}
