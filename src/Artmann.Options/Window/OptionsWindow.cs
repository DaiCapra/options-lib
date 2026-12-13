using Super.Ui;

namespace Artmann.Options;

/// <summary>
/// The model and view of an options window: tabs of rows, a search bar per tab, a working copy, and Apply, Ok and
/// Cancel. Host it two ways: <see cref="View"/> draws everything, frame and buttons included, through the controls;
/// <see cref="Content"/> draws the tabs, search and rows only, for a game with its own frame that calls
/// <see cref="Apply"/>, <see cref="Ok"/> and <see cref="Cancel"/> from its own buttons.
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
    private readonly List<UiView> _shown = [];
    private readonly List<string> _tabLabels = [];
    private T _baseline;
    private bool _checked;
    private int _selected;

    // One delegate for the search bar, so a control that memoizes on its callback sees the same one each frame.
    private Action<string>? _setQuery;

    /// <summary>A window over this store. Without controls it draws with <see cref="PlainOptionControls"/>.</summary>
    public OptionsWindow(IOptionsStore<T> store, IOptionControls? controls = null, OptionsWindowSettings? settings = null)
    {
        _store = store;
        Controls = controls ?? new PlainOptionControls();
        _settings = settings ?? new OptionsWindowSettings();
        Drawers = OptionRowDrawers<T>.WithBuiltIns();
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

    /// <summary>How rows are drawn. Register a new row kind here, or with <see cref="Draw{TRow}"/>.</summary>
    public OptionRowDrawers<T> Drawers { get; }

    /// <summary>The controls the window draws with.</summary>
    public IOptionControls Controls { get; }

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

    /// <summary>The names of the tabs, as given.</summary>
    public IReadOnlyList<string> TabNames => _tabs.Select(tab => tab.Name).ToArray();

    /// <summary>The extra buttons of the open tab, for a host that draws its own.</summary>
    public IReadOnlyList<TabButton> Buttons => _tabs.Count == 0 ? [] : _tabs[_selected].Buttons;

    /// <summary>The search text of the open tab.</summary>
    public string Query
    {
        get => _tabs.Count == 0 ? "" : _queries[_selected];
        set
        {
            if (_tabs.Count > 0)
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
        _checked = false;
        return this;
    }

    /// <summary>Adds a tab that is a view of the host's own, which can read and edit <see cref="Options"/>.</summary>
    public OptionsWindow<T> Tab(
        string name,
        Func<UiView> customView,
        IEnumerable<TabButton>? buttons = null,
        bool search = false)
    {
        var tab = TabNamed(name);
        tab.Custom = customView;
        tab.Buttons.AddRange(buttons ?? []);
        tab.Search = search;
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

    /// <summary>Says how a row kind is drawn. It replaces the drawer a kind already has, built-in kinds too.</summary>
    public OptionsWindow<T> Draw<TRow>(Func<TRow, RowContext<T>, UiView> draw)
        where TRow : OptionRow<T>
    {
        Drawers.Draw(draw);
        _checked = false;
        return this;
    }

    /// <summary>Throws, naming the kind, if a row can't be drawn. It runs by itself on the first layout.</summary>
    public void Validate()
    {
        foreach (var tab in _tabs)
        {
            foreach (var row in tab.Rows)
            {
                if (!Drawers.CanDraw(row.GetType()))
                {
                    throw OptionRowDrawers<T>.Missing(row.GetType());
                }
            }
        }

        _checked = true;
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
        foreach (var tab in _tabs)
        {
            foreach (var row in tab.Rows)
            {
                if (row is IPreviewingRow<T> previewing)
                {
                    previewing.Show(stored);
                }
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

    /// <summary>Tabs, search and rows, for a host with its own frame.</summary>
    public UiView Content()
    {
        if (!_checked)
        {
            Validate();
        }

        if (_tabs.Count == 0)
        {
            return new VStack();
        }

        _tabLabels.Clear();
        foreach (var tab in _tabs)
        {
            _tabLabels.Add(_settings.Label(tab.Name));
        }

        return Controls.Tabs(_tabLabels, _selected, SelectTab, Page(_tabs[_selected]));
    }

    /// <summary>Everything, frame and buttons included, through the controls. A confirmation is shown over it.</summary>
    public UiView View()
    {
        var buttons = new List<FrameButton>();
        foreach (var extra in Buttons)
        {
            buttons.Add(new FrameButton(extra.Id, _settings.Label(extra.LabelKey), extra.Click, extra.Enabled?.Invoke() ?? true));
        }

        buttons.Add(new FrameButton("Apply", _settings.Label(_settings.ApplyKey), Apply, CanApply));
        buttons.Add(new FrameButton("Ok", _settings.Label(_settings.OkKey), Ok, true));
        buttons.Add(new FrameButton("Cancel", _settings.Label(_settings.CancelKey), Cancel, true));
        var frame = Controls.Frame(new FrameControl(Content(), buttons));
        if (Confirm is not { } confirm)
        {
            return frame;
        }

        return new ZStack
        {
            frame,
            Controls.Confirm(new ConfirmControl(
                _settings.Label(confirm.MessageKey),
                (int)Math.Ceiling(confirm.SecondsLeft),
                _settings.Label(_settings.KeepKey),
                _settings.Label(_settings.RevertKey),
                confirm.Keep,
                confirm.Revert)),
        };
    }

    private void SelectTab(int index) => SelectedTab = index;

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

    private UiView Page(WindowTab tab)
    {
        if (tab.Custom is { } custom)
        {
            return custom();
        }

        _shown.Clear();
        var query = _queries[_selected];
        foreach (var row in tab.Rows)
        {
            var context = ContextOf(row);
            context.Label = _settings.Label(row.LabelKey);
            if (query.Length > 0 && !_settings.Matches(context.Label, query))
            {
                continue;
            }

            context.Options = Options;
            context.Disabled = row.Disabled?.Invoke(Options) ?? false;
            _shown.Add(Drawers.Build(row, context));
        }

        var list = Controls.List(_shown.ToArray());
        if (!tab.Search)
        {
            return list;
        }

        var search = Controls.Search(query, _settings.Label(_settings.SearchKey), _setQuery ??= text => _queries[_selected] = text);
        return new VStack(HorizontalAlignment.Leading, 8f)
        {
            search,
            list.Frame(maxHeight: UiExtensions.Infinity),
        };
    }

    private RowContext<T> ContextOf(OptionRow<T> row)
    {
        if (_contexts.TryGetValue(row, out var context))
        {
            return context;
        }

        context = new RowContext<T>(Controls, () => RowChanged(row), () => ResetRow(row));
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
            _queries.Add("");
        }

        return tab;
    }

    private sealed class WindowTab(string name)
    {
        public string Name { get; } = name;

        public List<OptionRow<T>> Rows { get; } = [];

        public List<TabButton> Buttons { get; } = [];

        public Func<UiView>? Custom { get; set; }

        public bool Search { get; set; }
    }
}
