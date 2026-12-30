using Super.Ui;

namespace Artmann.Options.Super;

/// <summary>
/// The view of an <see cref="OptionsWindow{T}"/>, drawn through <see cref="IOptionControls"/>. Host it two ways:
/// <see cref="View"/> draws everything, frame and buttons included; <see cref="Content"/> draws the tabs, search and
/// rows only, for a game with its own frame that calls the window's Apply, Ok and Cancel from its own buttons.
/// </summary>
public sealed class OptionsView<T>
    where T : class
{
    private readonly Dictionary<string, Func<UiView>> _custom = [];
    private readonly Dictionary<string, Func<string, IReadOnlyList<UiView>>> _customMatches = [];
    private readonly List<UiView> _shown = [];
    private readonly Action<int> _selectTab;
    private readonly Action<string> _setQuery;
    private int _checkedRevision = -1;

    /// <summary>A view of this window. Without controls it draws with <see cref="PlainOptionControls"/>.</summary>
    public OptionsView(OptionsWindow<T> window, IOptionControls? controls = null)
    {
        Window = window;
        Controls = controls ?? new PlainOptionControls();
        Drawers = new OptionRowDrawers<T>(Controls);
        // One delegate each, so a control that memoizes on its callback sees the same one every frame.
        _selectTab = SelectTab;
        _setQuery = text => Window.Query = text;
    }

    /// <summary>The window this draws.</summary>
    public OptionsWindow<T> Window { get; }

    /// <summary>The controls the view draws with. A drawer of a new row kind builds on the stock looks through them.</summary>
    public IOptionControls Controls { get; }

    /// <summary>How rows are drawn. Register a new row kind here, or with <see cref="Draw{TRow}"/>.</summary>
    public OptionRowDrawers<T> Drawers { get; }

    /// <summary>Says how a row kind is drawn. It replaces the drawer a kind already has, built-in kinds too.</summary>
    public OptionsView<T> Draw<TRow>(Func<TRow, RowContext<T>, UiView> draw)
        where TRow : OptionRow<T>
    {
        Drawers.Draw(draw);
        _checkedRevision = -1;
        return this;
    }

    /// <summary>
    /// Adds a tab that is a view of the host's own, which can read and edit the window's options.
    /// <paramref name="matches"/> gives its rows for the text of a shared search; without it a search leaves the tab out.
    /// </summary>
    public OptionsView<T> Tab(
        string name,
        Func<UiView> customView,
        IEnumerable<TabButton>? buttons = null,
        Func<string, IReadOnlyList<UiView>>? matches = null)
    {
        _custom[name] = customView;
        if (matches is not null)
        {
            _customMatches[name] = matches;
        }

        Window.Tab(name, buttons: buttons);
        return this;
    }

    /// <summary>Throws, naming the kind, if a row can't be drawn. It runs by itself on the first layout.</summary>
    public void Validate()
    {
        foreach (var row in Window.AllRows())
        {
            if (!Drawers.CanDraw(row.GetType()))
            {
                throw OptionRowDrawers<T>.Missing(row.GetType());
            }
        }

        _checkedRevision = Window.Revision;
    }

    /// <summary>Tabs, search and rows, for a host with its own frame.</summary>
    public UiView Content()
    {
        if (_checkedRevision != Window.Revision)
        {
            Validate();
        }

        if (Window.TabNames.Count == 0)
        {
            return Controls.Empty();
        }

        if (!Window.Settings.SharedSearch)
        {
            return Controls.Tabs(Window.TabLabels(), Window.SelectedTab, _selectTab, Page());
        }

        var tabs = Window.IsSearchingAll
            ? Controls.Tabs(Window.TabLabels(), -1, _selectTab, Matches())
            : Controls.Tabs(Window.TabLabels(), Window.SelectedTab, _selectTab, Page());
        return Controls.SharedSearch(SearchBar(), tabs);
    }

    /// <summary>Everything, frame and buttons included, through the controls. A confirmation is shown over it.</summary>
    public UiView View()
    {
        var settings = Window.Settings;
        var buttons = new List<FrameButton>();
        foreach (var extra in Window.Buttons)
        {
            buttons.Add(new FrameButton(extra.Id, settings.Label(extra.LabelKey), extra.Click, extra.Enabled?.Invoke() ?? true));
        }

        buttons.Add(new FrameButton("Apply", settings.Label(settings.ApplyKey), Window.Apply, Window.CanApply));
        buttons.Add(new FrameButton("Ok", settings.Label(settings.OkKey), Window.Ok, true));
        buttons.Add(new FrameButton("Cancel", settings.Label(settings.CancelKey), Window.Cancel, true));
        var frame = Controls.Frame(new FrameControl(Content(), buttons));
        if (Window.Confirm is not { } confirm)
        {
            return frame;
        }

        return Controls.Overlay(frame, Controls.Confirm(new ConfirmControl(
            settings.Label(confirm.MessageKey),
            (int)Math.Ceiling(confirm.SecondsLeft),
            settings.Label(settings.KeepKey),
            settings.Label(settings.RevertKey),
            confirm.Keep,
            confirm.Revert)));
    }

    // A tab picked during a shared search opens in full, so the search ends.
    private void SelectTab(int index)
    {
        Window.SelectedTab = index;
        if (Window.Settings.SharedSearch)
        {
            Window.Query = "";
        }
    }

    private UiView SearchBar() =>
        Controls.Search(Window.Query, Window.Settings.Label(Window.Settings.SearchKey), _setQuery);

    // The matches of every tab, each tab's under its name.
    private UiView Matches()
    {
        _shown.Clear();
        for (var tab = 0; tab < Window.TabNames.Count; tab++)
        {
            var name = Window.TabNames[tab];
            var heading = _shown.Count;
            foreach (var context in Window.VisibleRows(tab))
            {
                _shown.Add(Drawers.Build(context.Row, context));
            }

            if (_customMatches.TryGetValue(name, out var matches))
            {
                _shown.AddRange(matches(Window.Query));
            }

            if (_shown.Count > heading)
            {
                _shown.Insert(heading, Controls.Heading(Window.Settings.Label(name)));
            }
        }

        if (_shown.Count == 0)
        {
            _shown.Add(Controls.NoMatches(Window.Settings.Label(Window.Settings.SearchEmptyKey)));
        }

        return Controls.List(_shown.ToArray());
    }

    private UiView Page()
    {
        if (_custom.TryGetValue(Window.TabNames[Window.SelectedTab], out var custom))
        {
            return custom();
        }

        _shown.Clear();
        foreach (var context in Window.VisibleRows())
        {
            _shown.Add(Drawers.Build(context.Row, context));
        }

        var list = Controls.List(_shown.ToArray());
        var search = Window.HasSearch ? SearchBar() : null;
        return Controls.Page(search, list);
    }
}
