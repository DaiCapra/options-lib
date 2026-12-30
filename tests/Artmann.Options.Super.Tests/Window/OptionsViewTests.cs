using Artmann.Options.Tests.Support;
using Super.Ui;

namespace Artmann.Options.Super.Tests.Window;

public sealed class OptionsViewTests
{
    private sealed record ColorRow(string Id, string LabelKey) : OptionRow<TestOptions>(Id, LabelKey);

    private sealed record UnknownRow(string Id, string LabelKey) : OptionRow<TestOptions>(Id, LabelKey);

    private static ToggleRow<TestOptions> VSync => Row.Toggle<TestOptions>("VSync", "V-sync", o => o.VSync, (o, v) => o.VSync = v);

    private static SliderRow<TestOptions> Volume(Action<float>? preview = null) =>
        Row.Slider<TestOptions>("Volume", "Master volume", o => o.Volume, (o, v) => o.Volume = v, 0f, 1f, 0.5f, preview: preview);

    private static TextRow<TestOptions> Name => Row.Text<TestOptions>("Name", "Player name", o => o.Name, (o, v) => o.Name = v);

    private static (OptionsWindow<TestOptions> Window, OptionsView<TestOptions> View) Make(
        OptionsWindowSettings? settings = null,
        IOptionControls? controls = null,
        Action<float>? preview = null)
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore(), settings)
            .Tab("display", VSync, Name)
            .Tab("audio", Volume(preview));
        return (window, new OptionsView<TestOptions>(window, controls));
    }

    [Fact]
    public void Search_Hides_Rows_Whose_Label_Does_Not_Match()
    {
        var counter = new CountingControls();
        var (window, view) = Make(controls: counter);
        window.Query = "NAME";

        view.Content();

        Assert.Equal(1, counter.Rows);
    }

    [Fact]
    public void Search_Uses_The_Match_Function_From_The_Settings()
    {
        var counter = new CountingControls();
        var (window, view) = Make(new OptionsWindowSettings { Matches = (_, _) => true }, counter);
        window.Query = "zzz";

        view.Content();

        Assert.Equal(2, counter.Rows);
    }

    [Fact]
    public void An_Undrawable_Row_Kind_Throws_And_Names_The_Kind()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore()).Tab("x", new UnknownRow("a", "A"));
        var view = new OptionsView<TestOptions>(window);

        var error = Assert.Throws<InvalidOperationException>(() => view.Content());

        Assert.Contains("UnknownRow", error.Message);
    }

    [Fact]
    public void Validate_Throws_For_An_Undrawable_Row_On_A_Tab_That_Is_Not_Open()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore())
            .Tab("a", VSync)
            .Tab("b", new UnknownRow("a", "A"));
        var view = new OptionsView<TestOptions>(window);

        var error = Assert.Throws<InvalidOperationException>(view.Validate);

        Assert.Contains("UnknownRow", error.Message);
    }

    [Fact]
    public void A_Row_Added_After_The_First_Layout_Is_Checked_Too()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore()).Tab("a", VSync);
        var view = new OptionsView<TestOptions>(window);
        view.Content();

        window.Tab("b", new UnknownRow("a", "A"));

        Assert.Throws<InvalidOperationException>(() => view.Content());
    }

    [Fact]
    public void A_Registered_Custom_Row_Kind_Is_Drawn()
    {
        var drawn = 0;
        var window = new OptionsWindow<TestOptions>(new FakeStore()).Tab("x", new ColorRow("Color", "Colour"));
        var view = new OptionsView<TestOptions>(window)
            .Draw<ColorRow>((row, context) =>
            {
                drawn++;
                return new Text(context.Options.Color + row.Id);
            });

        view.Content();

        Assert.Equal(1, drawn);
    }

    [Fact]
    public void A_Registered_Kind_Replaces_How_A_Built_In_Kind_Is_Drawn()
    {
        var counter = new CountingControls();
        var (_, view) = Make(controls: counter);
        var replaced = 0;
        view.Draw<ToggleRow<TestOptions>>((_, _) =>
        {
            replaced++;
            return new Text("x");
        });

        view.Content();

        Assert.Equal(1, replaced);
        Assert.Equal(1, counter.Rows);
    }

    [Fact]
    public void A_Custom_Row_Builds_Its_Own_View_From_Its_Context()
    {
        var seen = new List<string>();
        var window = new OptionsWindow<TestOptions>(new FakeStore())
            .Tab("x", new CustomRow<TestOptions>("Mine", "My row", c =>
            {
                seen.Add(c.Label + ":" + c.Options.Name);
                return new Text("mine");
            }));
        window.Options.Name = "Ada";

        new OptionsView<TestOptions>(window).Content();

        Assert.Equal(["My row:Ada"], seen);
    }

    [Fact]
    public void Right_Click_Default_Goes_Into_The_Working_Copy_And_Previews()
    {
        var heard = new List<float>();
        var (window, view) = Make(preview: heard.Add);
        window.Options.Volume = 0.9f;
        var probe = new ResetProbe(view);

        window.SelectedTab = 1;
        view.Content();
        probe.Reset("Volume");

        Assert.Equal(0.5f, window.Options.Volume);
        Assert.Equal(0.5f, Assert.Single(heard));
    }

    [Fact]
    public void A_Disabled_Row_Ignores_Right_Click()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore()).Tab("x", VSync with { Disabled = _ => true });
        var view = new OptionsView<TestOptions>(window);
        var probe = new ResetProbe(view);
        window.Options.VSync = true;
        view.Content();

        probe.Reset("VSync");

        Assert.True(window.Options.VSync);
    }

    [Fact]
    public void A_Custom_Tab_Shows_The_View_Of_The_Host_And_Keeps_Its_Buttons()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore());
        var view = new OptionsView<TestOptions>(window, new CountingControls())
            .Tab("keys", () => new Text("keys view"), [new TabButton("ResetKeys", "Reset", () => { })]);

        var content = view.Content();

        Assert.Equal(["ResetKeys"], window.Buttons.Select(b => b.Id));
        Assert.IsType<Text>(content);
    }

    [Fact]
    public void A_Custom_Tab_Is_Drawn_Only_While_It_Is_Open()
    {
        var drawn = 0;
        var window = new OptionsWindow<TestOptions>(new FakeStore()).Tab("rows", VSync);
        var view = new OptionsView<TestOptions>(window, new CountingControls())
            .Tab("keys", () =>
            {
                drawn++;
                return new Text("keys");
            });

        view.Content();
        Assert.Equal(0, drawn);
        window.SelectedTab = 1;
        view.Content();

        Assert.Equal(1, drawn);
    }

    [Fact]
    public void A_Window_Without_Tabs_Draws_The_Empty_View()
    {
        var counter = new CountingControls();

        new OptionsView<TestOptions>(new OptionsWindow<TestOptions>(new FakeStore()), counter).Content();

        Assert.Equal(1, counter.Empties);
    }

    [Fact]
    public void The_Search_Bar_Is_Drawn_Only_On_A_Tab_With_Search()
    {
        var counter = new CountingControls();
        var window = new OptionsWindow<TestOptions>(new FakeStore(), new OptionsWindowSettings { Search = false })
            .Tab("a", VSync)
            .Tab("b", [Name], search: true);
        var view = new OptionsView<TestOptions>(window, counter);

        view.Content();
        Assert.Equal(0, counter.Searches);
        window.SelectedTab = 1;
        view.Content();

        Assert.Equal(1, counter.Searches);
    }

    [Fact]
    public void The_Search_Bar_Sets_The_Query_Of_The_Open_Tab_Through_One_Callback()
    {
        var counter = new CountingControls();
        var (window, view) = Make(controls: counter);

        view.Content();
        var first = counter.SetQuery!;
        view.Content();
        first("name");

        Assert.Same(first, counter.SetQuery);
        Assert.Equal("name", window.Query);
    }

    [Fact]
    public void A_Shared_Search_Draws_The_Matches_Of_Every_Tab_Under_Their_Names()
    {
        var counter = new CountingControls();
        var window = new OptionsWindow<TestOptions>(new FakeStore(), new OptionsWindowSettings { SharedSearch = true })
            .Tab("display", VSync, Name)
            .Tab("audio", Volume());
        var asked = new List<string>();
        var view = new OptionsView<TestOptions>(window, counter)
            .Tab("keys", () => new Text("keys"), matches: query =>
            {
                asked.Add(query);
                return [new Text("a key")];
            })
            .Tab("other", () => new Text("other"));

        view.Content();
        Assert.Equal((1, 0), (counter.Searches, counter.Selected));
        Assert.Empty(counter.Headings);

        window.Query = "volume";
        view.Content();

        Assert.Equal(["audio", "keys"], counter.Headings);
        Assert.Equal(["volume"], asked);
        Assert.Equal(-1, counter.Selected);
        Assert.Equal(0, counter.EmptySearches);
    }

    [Fact]
    public void A_Shared_Search_Without_Matches_Says_So()
    {
        var counter = new CountingControls();
        var (window, view) = Make(new OptionsWindowSettings { SharedSearch = true }, counter);
        window.Query = "zzz";

        view.Content();

        Assert.Empty(counter.Headings);
        Assert.Equal(1, counter.EmptySearches);
    }

    [Fact]
    public void Picking_A_Tab_Ends_A_Shared_Search()
    {
        var counter = new CountingControls();
        var (window, view) = Make(new OptionsWindowSettings { SharedSearch = true }, counter);
        window.Query = "name";
        view.Content();

        counter.SelectTab!(1);

        Assert.Equal(("", 1), (window.Query, window.SelectedTab));
    }

    [Fact]
    public void The_Plain_Controls_Draw_A_Shared_Search()
    {
        var (window, view) = Make(new OptionsWindowSettings { SharedSearch = true });
        window.Query = "name";

        Assert.NotNull(view.View());
    }

    [Fact]
    public void The_Tabs_Get_Their_Labels_And_Selection_And_Change_The_Window()
    {
        var counter = new CountingControls();
        var (window, view) = Make(new OptionsWindowSettings { Label = k => k.ToUpperInvariant() }, counter);

        view.Content();
        counter.SelectTab!(1);

        Assert.Equal(["DISPLAY", "AUDIO"], counter.TabLabels);
        Assert.Equal(1, window.SelectedTab);
    }

    [Fact]
    public void The_Frame_Gets_The_Buttons_With_The_Labels_And_State()
    {
        var counter = new CountingControls();
        var window = new OptionsWindow<TestOptions>(new FakeStore(), new OptionsWindowSettings { Label = k => "<" + k + ">" })
            .Tab("a", [VSync], buttons: [new TabButton("Extra", "extra", () => { }) { Enabled = () => false }]);
        var view = new OptionsView<TestOptions>(window, counter);

        view.View();

        Assert.Equal(["Extra", "Apply", "Ok", "Cancel"], counter.Buttons.Select(b => b.Id));
        Assert.Equal(["<extra>", "<Apply>", "<Ok>", "<Cancel>"], counter.Buttons.Select(b => b.Label));
        Assert.Equal([false, false, true, true], counter.Buttons.Select(b => b.Enabled));

        window.Options.VSync = true;
        view.View();

        Assert.True(counter.Buttons.Single(b => b.Id == "Apply").Enabled);
    }

    [Fact]
    public void A_Waiting_Confirmation_Is_Drawn_Over_The_Frame()
    {
        var counter = new CountingControls();
        var section = new OptionsSection<TestOptions>("a", VSync)
        {
            OnApplied = (previous, _) => new PendingConfirm<TestOptions>("keep it?", 15f, () => previous),
        };
        var window = new OptionsWindow<TestOptions>(new FakeStore()).Section(section);
        var view = new OptionsView<TestOptions>(window, counter);
        view.View();
        Assert.Equal(0, counter.Overlays);

        window.Options.VSync = true;
        window.Apply();
        window.Update(2.2f);
        view.View();

        Assert.Equal(1, counter.Overlays);
        Assert.Equal(("keep it?", 13), (counter.Confirmed!.Message, counter.Confirmed.SecondsLeft));
        Assert.Equal(("Keep", "Revert"), (counter.Confirmed.KeepLabel, counter.Confirmed.RevertLabel));
    }

    [Fact]
    public void The_Default_Controls_Are_The_Plain_Ones()
    {
        var view = new OptionsView<TestOptions>(new OptionsWindow<TestOptions>(new FakeStore()));

        Assert.IsType<PlainOptionControls>(view.Controls);
    }

    /// <summary>Counts the rows a window draws, and keeps what the view gave the controls.</summary>
    private sealed class CountingControls : IOptionControls
    {
        public int Rows { get; private set; }

        public int Empties { get; private set; }

        public int Searches { get; private set; }

        public int EmptySearches { get; private set; }

        public int Selected { get; private set; }

        public List<string> Headings { get; } = [];

        public int Overlays { get; private set; }

        public Action<string>? SetQuery { get; private set; }

        public Action<int>? SelectTab { get; private set; }

        public IReadOnlyList<string> TabLabels { get; private set; } = [];

        public IReadOnlyList<FrameButton> Buttons { get; private set; } = [];

        public ConfirmControl? Confirmed { get; private set; }

        public UiView Toggle(ToggleControl control) => Count();

        public UiView Slider(SliderControl control) => Count();

        public UiView Dropdown<TValue>(DropdownControl<TValue> control) => Count();

        public UiView Text(TextControl control) => Count();

        public UiView Tabs(IReadOnlyList<string> labels, int selected, Action<int> change, UiView page)
        {
            TabLabels = labels.ToArray();
            SelectTab = change;
            Selected = selected;
            return page;
        }

        public UiView Heading(string label)
        {
            Headings.Add(label);
            return new Text(label);
        }

        public UiView NoMatches(string text)
        {
            EmptySearches++;
            return new Text(text);
        }

        public UiView Search(string query, string placeholder, Action<string> change)
        {
            Searches++;
            SetQuery = change;
            return new Text("");
        }

        public UiView List(IReadOnlyList<UiView> rows) => new VStack();

        public UiView Page(UiView? search, UiView list) => list;

        public UiView Empty()
        {
            Empties++;
            return new VStack();
        }

        public UiView Frame(FrameControl control)
        {
            Buttons = control.Buttons;
            return control.Content;
        }

        public UiView Confirm(ConfirmControl control)
        {
            Confirmed = control;
            return new Text("");
        }

        public UiView Overlay(UiView frame, UiView prompt)
        {
            Overlays++;
            return frame;
        }

        private UiView Count()
        {
            Rows++;
            return new Text("");
        }
    }

    /// <summary>Reaches a row's right-click callback through a drawer, as a host's own view would.</summary>
    private sealed class ResetProbe
    {
        private readonly Dictionary<string, Action> _resets = [];

        public ResetProbe(OptionsView<TestOptions> view)
        {
            view.Draw<ToggleRow<TestOptions>>((row, c) => Capture(row.Id, c.Reset));
            view.Draw<SliderRow<TestOptions>>((row, c) => Capture(row.Id, c.Reset));
        }

        public void Reset(string id) => _resets[id]();

        private UiView Capture(string id, Action reset)
        {
            _resets[id] = reset;
            return new Text(id);
        }
    }
}
