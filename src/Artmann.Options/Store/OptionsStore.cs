using Super;

namespace Artmann.Options;

/// <summary>
/// A game's options kept in a file: the held set, working copies, saving, and watching single values.
/// </summary>
public sealed class OptionsStore<T> : IOptionsStore<T>
    where T : class, new()
{
    private readonly IOptionsFile<T> _file;
    private readonly IOptionsCopier<T> _copier;
    private readonly List<IWatcher> _watchers = [];

    /// <summary>Loads the options from <paramref name="file"/>. The copier defaults to JSON.</summary>
    public OptionsStore(IOptionsFile<T> file, IOptionsCopier<T>? copier = null)
    {
        _file = file;
        _copier = copier ?? new JsonOptionsCopier<T>();
        Current = file.Load();
    }

    /// <summary>Keeps options in <paramref name="userData"/>, or in memory when it is null.</summary>
    public OptionsStore(UserData? userData)
        : this(userData == null ? new MemoryOptionsFile<T>() : new UserDataOptionsFile<T>(userData))
    {
    }

    /// <inheritdoc />
    public event Action<T, T>? Changed;

    /// <summary>Raised after a successful save.</summary>
    public event Action? Saved;

    /// <summary>Raised when saving failed. The options are still current.</summary>
    public event Action<Exception>? SaveFailed;

    /// <inheritdoc />
    public T Current { get; private set; }

    /// <inheritdoc />
    public T Edit() => _copier.Copy(Current);

    /// <inheritdoc />
    public T Copy(T value) => _copier.Copy(value);

    /// <inheritdoc />
    public bool Same(T a, T b) => _copier.Same(a, b);

    /// <inheritdoc />
    public void Apply(T value)
    {
        T previous = Current;
        Current = _copier.Copy(value);
        TrySave();
        Changed?.Invoke(previous, Current);
        Poll();
    }

    /// <inheritdoc />
    public void Save()
    {
        TrySave();
        // Changed in place, so the earlier set is gone: both sides are the same object.
        Changed?.Invoke(Current, Current);
        Poll();
    }

    /// <summary>
    /// Calls <paramref name="changed"/> with the selected value on the first run of the watchers, then whenever it differs after an
    /// <see cref="Apply"/>, <see cref="Save"/> or <see cref="Poll"/>. Dispose the result to stop.
    /// </summary>
    public IDisposable Watch<TValue>(Func<T, TValue> select, Action<TValue> changed)
    {
        var watcher = new Watcher<TValue>(select, changed);
        _watchers.Add(watcher);
        return new Subscription(() => _watchers.Remove(watcher));
    }

    /// <summary>Runs every watcher now; those whose value changed are called.</summary>
    public void Poll()
    {
        foreach (IWatcher watcher in _watchers.ToArray())
        {
            if (_watchers.Contains(watcher))
            {
                watcher.Run(Current);
            }
        }
    }

    /// <summary>Makes every watcher forget what it saw, so the next run calls all of them.</summary>
    public void Forget()
    {
        foreach (IWatcher watcher in _watchers)
        {
            watcher.Forget();
        }
    }

    private void TrySave()
    {
        try
        {
            _file.Save(Current);
        }
        catch (Exception e)
        {
            SaveFailed?.Invoke(e);
            return;
        }

        Saved?.Invoke();
    }

    private interface IWatcher
    {
        void Run(T options);

        void Forget();
    }

    private sealed class Watcher<TValue>(Func<T, TValue> select, Action<TValue> changed) : IWatcher
    {
        private TValue? _seen;
        private bool _hasSeen;

        public void Run(T options)
        {
            TValue value = select(options);
            if (_hasSeen && EqualityComparer<TValue>.Default.Equals(_seen, value))
            {
                return;
            }

            _seen = value;
            _hasSeen = true;
            changed(value);
        }

        public void Forget() => _hasSeen = false;
    }

    private sealed class Subscription(Action remove) : IDisposable
    {
        public void Dispose() => remove();
    }
}
