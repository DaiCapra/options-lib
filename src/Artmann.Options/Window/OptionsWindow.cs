namespace Artmann.Options;

/// <summary>
/// The model of an options window: tabs of rows, a search query per tab or one for all of them, a working copy, and Apply, Ok and Cancel.
/// It draws nothing. A view layer reads <see cref="TabLabels"/>, <see cref="VisibleRows"/> and the rest each frame
/// and calls <see cref="Apply"/>, <see cref="Ok"/> and <see cref="Cancel"/> from its buttons.
/// </summary>
public sealed class OptionsWindow<T>
    where T : class
{
    private readonly IOptionsStore<T> _store;
    private readonly OptionsWindowSettings _settings;
    private readonly List<WindowTab> _tabs = [];
    private readonly List<IOptionsSection<T>> _sections = [];
    private readonly List<string> _queries = [];
    private readonly Dictionary<OptionRow<T>, RowContext<T>> _contexts = [];
    private readonly List<RowContext<T>> _visible = [];
    private readonly List<string> _tabNames = [];
    private readonly List<string> _tabLabels = [];
    private T _baseline;
    private int _selected;
    private string _sharedQuery = "";

    /// <summary>A window over this store.</summary>
    public OptionsWindow(IOptionsStore<T> store, OptionsWindowSettings? settings = null)
    {
        _store = store;
        _settings = settings ?? new OptionsWindowSettings();
        Options = store.Edit();
        _baseline = store.Copy(Options);
    }

    /// <summary>Raised after Apply, with the options before and after.</summary>
    public event Action<T, T>? Applied;

    /// <summary>Raised when the window is cancelled, after the previews were undone.</summary>
    public event Action? Cancelled;

    /// <summary>Raised after a confirmation reverted, with the options gone back to.</summary>
    public event Action<T>? Reverted;

    /// <summary>Raised when Ok or Cancel closes the window.</summary>
    public event Action? Closed;

    /// <summary>What the window is tuned with: the label lookup and the keys of its own texts.</summary>
    public OptionsWindowSettings Settings => _settings;

    /// <summary>Counts the changes to tabs and sections, so a view layer can check again what it has to draw.</summary>
    public int Revision { get; private set; }

    /// <summary>
    /// The working copy the rows edit. A host with views of its own edits it directly, then calls <see cref="Edited"/>,
    /// or replaces it.
    /// </summary>
    public T Options { get; set; }

    /// <summary>Whether the window is open: from the start, until Ok or Cancel, and again after <see cref="Open"/>.</summary>
    public bool IsOpen { get; private set; } = true;

    /// <summary>Whether the working copy differs from what was opened or last applied.</summary>
    public bool CanApply => !_store.Same(Options, _baseline);

    /// <summary>The confirmation waiting for an answer, or null.</summary>
    public ActiveConfirm? Confirm { get; private set; }

    /// <summary>The index of the open tab.</summary>
    public int SelectedTab
    {
        get => _selected;
        set => _selected = Math.Clamp(value, 0, Math.Max(0, _tabs.Count - 1));
    }

    /// <summary>The names of the tabs, as given. The same list each call.</summary>
    public IReadOnlyList<string> TabNames => _tabNames;

    /// <summary>The names of the tabs through the label lookup. The same list each call, filled in again by it.</summary>
    public IReadOnlyList<string> TabLabels()
    {
        _tabLabels.Clear();
        foreach (var name in _tabNames)
        {
            _tabLabels.Add(_settings.Label(name));
        }

        return _tabLabels;
    }

    /// <summary>The extra buttons of the open tab, for a host that draws its own. None while a shared search shows its matches.</summary>
    public IReadOnlyList<TabButton> Buttons => _tabs.Count == 0 || IsSearchingAll ? [] : _tabs[_selected].Buttons;

    /// <summary>Whether the open tab has a search bar of its own. Never with a shared search.</summary>
    public bool HasSearch => !_settings.SharedSearch && _tabs.Count > 0 && _tabs[_selected].Search;

    /// <summary>Whether a shared search has a text, so the matches of every tab show in place of the open one.</summary>
    public bool IsSearchingAll => _settings.SharedSearch && Query.Length > 0;

    /// <summary>The search text of the open tab, or of the whole window with a shared search.</summary>
    public string Query
    {
        get => _tabs.Count == 0 ? "" : _settings.SharedSearch ? _sharedQuery : _queries[_selected];
        set
        {
            if (_settings.SharedSearch)
            {
                _sharedQuery = _tabs.Count > 0 ? value : "";
            }
            else if (_tabs.Count > 0)
            {
                _queries[_selected] = value;
            }
        }
    }

    /// <summary>Adds a tab of rows. A tab of the same name gets the rows added to it.</summary>
    public OptionsWindow<T> Tab(string name, params OptionRow<T>[] rows) => Tab(name, (IEnumerable<OptionRow<T>>)rows);

    /// <summary>Adds a tab of rows, with extra buttons, and a search bar if <paramref name="search"/> or the settings say so.</summary>
    public OptionsWindow<T> Tab(
        string name,
        IEnumerable<OptionRow<T>> rows,
        IEnumerable<TabButton>? buttons = null,
        bool? search = null)
    {
        var tab = TabNamed(name);
        tab.Rows.AddRange(rows);
        tab.Buttons.AddRange(buttons ?? []);
        tab.Search = search ?? tab.Search;
        Revision++;
        return this;
    }

    /// <summary>Adds a tab with no rows, for a view layer to put its own content in.</summary>
    public OptionsWindow<T> Tab(string name, bool search = false, IEnumerable<TabButton>? buttons = null)
    {
        var tab = TabNamed(name);
        tab.Buttons.AddRange(buttons ?? []);
        tab.Search = search;
        Revision++;
        return this;
    }

    /// <summary>Adds a section: its rows go into its tab, and its hooks run as the window opens, applies and cancels.</summary>
    public OptionsWindow<T> Section(IOptionsSection<T> section)
    {
        _sections.Add(section);
        Tab(section.Tab, section.Rows);
        section.ReadLive(Options);
        _baseline = _store.Copy(Options);
        return this;
    }

    /// <summary>Opens the window again: a fresh working copy with the live values, the first tab, no searches.</summary>
    public void Open()
    {
        Options = _store.Edit();
        foreach (var section in _sections)
        {
            section.ReadLive(Options);
        }

        _baseline = _store.Copy(Options);
        _selected = 0;
        _sharedQuery = "";
        for (var i = 0; i < _queries.Count; i++)
        {
            _queries[i] = "";
        }

        IsOpen = true;
    }

    /// <summary>
    /// Makes the same change to the working copy and to what it is compared against. For a change the host already
    /// stored itself while the window is open, so it neither enables Apply nor is undone by the next one.
    /// </summary>
    public void Amend(Action<T> change)
    {
        change(Options);
        change(_baseline);
    }

    /// <summary>Tells the window the working copy was edited outside the rows. With <c>ApplyImmediately</c> it is stored.</summary>
    public void Edited()
    {
        if (_settings.ApplyImmediately && CanApply)
        {
            Apply();
        }
    }

    /// <summary>Stores the working copy, runs the sections' hooks and asks for a confirmation if one wants it.</summary>
    public void Apply()
    {
        // What the window showed when it opened or last applied, live values included: a section that read the live
        // window compares against that, not against a stored value the window never showed.
        var previous = _store.Copy(_baseline);
        _store.Apply(Options);
        _baseline = _store.Copy(Options);
        var applied = _store.Current;
        Applied?.Invoke(previous, applied);
        foreach (var section in _sections)
        {
            if (section.Applied(previous, applied) is { } pending)
            {
                Ask(pending);
            }
        }
    }

    /// <summary>Applies and closes.</summary>
    public void Ok()
    {
        Apply();
        Close();
    }

    /// <summary>Undoes previews and the sections' changes, drops the working copy and closes.</summary>
    public void Cancel()
    {
        var stored = _store.Current;
        foreach (var row in AllRows())
        {
            if (row is IPreviewingRow<T> previewing)
            {
                previewing.Show(stored);
            }
        }

        foreach (var section in _sections)
        {
            section.Cancel(stored);
        }

        Cancelled?.Invoke();
        Close();
    }

    /// <summary>Counts a pending confirmation down, and reverts when it runs out. Call it each frame.</summary>
    public void Update(float deltaSeconds)
    {
        if (Confirm is not { } confirm)
        {
            return;
        }

        confirm.SecondsLeft -= deltaSeconds;
        if (confirm.SecondsLeft <= 0f)
        {
            confirm.Revert();
        }
    }

    /// <summary>The rows of every tab, in order. For a view layer to check that it can draw them all.</summary>
    public IEnumerable<OptionRow<T>> AllRows() => _tabs.SelectMany(tab => tab.Rows);

    /// <summary>
    /// The rows of the open tab that match its search, each with its label, whether it is disabled and the working
    /// copy as they are now. The same list each call, filled in again by it; so is each context.
    /// </summary>
    public IReadOnlyList<RowContext<T>> VisibleRows() => VisibleRows(_selected);

    /// <summary>The rows of one tab that match the search, as <see cref="VisibleRows()"/>. It fills in the same list.</summary>
    public IReadOnlyList<RowContext<T>> VisibleRows(int tab)
    {
        _visible.Clear();
        if (_tabs.Count == 0)
        {
            return _visible;
        }

        var query = _settings.SharedSearch ? _sharedQuery : _queries[tab];
        foreach (var row in _tabs[tab].Rows)
        {
            if (row.Hidden?.Invoke(Options) == true)
            {
                continue;
            }

            var context = ContextOf(row);
            context.Label = _settings.Label(row.LabelKey);
            if (query.Length > 0 && !_settings.Matches(context.Label, query))
            {
                continue;
            }

            context.Options = Options;
            context.Disabled = row.Disabled?.Invoke(Options) ?? false;
            _visible.Add(context);
        }

        return _visible;
    }

    private void Close()
    {
        IsOpen = false;
        Closed?.Invoke();
    }

    private void Ask(PendingConfirm<T> pending)
    {
        Confirm?.Keep();
        var seconds = pending.Seconds > 0f ? pending.Seconds : _settings.ConfirmSeconds;
        Confirm = new ActiveConfirm(
            pending.MessageKey,
            seconds,
            () =>
            {
                Confirm = null;
                pending.Keep?.Invoke();
            },
            () =>
            {
                Confirm = null;
                var back = pending.Revert();
                _store.Apply(back);
                Options = _store.Edit();
                _baseline = _store.Copy(Options);
                Reverted?.Invoke(back);
            });
    }

    private RowContext<T> ContextOf(OptionRow<T> row)
    {
        if (_contexts.TryGetValue(row, out var context))
        {
            return context;
        }

        context = new RowContext<T>(row, () => RowChanged(row), () => ResetRow(row));
        _contexts[row] = context;
        return context;
    }

    private void RowChanged(OptionRow<T> row)
    {
        if (row is IPreviewingRow<T> previewing)
        {
            previewing.Show(Options);
        }

        Edited();
    }

    private void ResetRow(OptionRow<T> row)
    {
        if (row.Disabled?.Invoke(Options) == true || row is not IResettableRow<T> resettable)
        {
            return;
        }

        resettable.Reset(Options);
        RowChanged(row);
    }

    private WindowTab TabNamed(string name)
    {
        var tab = _tabs.Find(t => t.Name == name);
        if (tab is null)
        {
            tab = new WindowTab(name) { Search = _settings.Search };
            _tabs.Add(tab);
            _tabNames.Add(name);
            _queries.Add("");
        }

        return tab;
    }

    private sealed class WindowTab(string name)
    {
        public string Name { get; } = name;

        public List<OptionRow<T>> Rows { get; } = [];

        public List<TabButton> Buttons { get; } = [];

        public bool Search { get; set; }
    }
}
