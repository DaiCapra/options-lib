using Artmann.Options;
using Super.Ui;

namespace Artmann.Options.Tests.Window;

public sealed class OptionsWindowTests
{
    private sealed record ColorRow(string Id, string LabelKey) : OptionRow<TestOptions>(Id, LabelKey);

    private sealed record UnknownRow(string Id, string LabelKey) : OptionRow<TestOptions>(Id, LabelKey);

    private static ToggleRow<TestOptions> VSync => Row.Toggle<TestOptions>("VSync", "V-sync", o => o.VSync, (o, v) => o.VSync = v);

    private static SliderRow<TestOptions> Volume(Action<float>? preview = null) =>
        Row.Slider<TestOptions>("Volume", "Master volume", o => o.Volume, (o, v) => o.Volume = v, 0f, 1f, 0.5f, preview: preview);

    private static TextRow<TestOptions> Name => Row.Text<TestOptions>("Name", "Player name", o => o.Name, (o, v) => o.Name = v);

    private static (OptionsWindow<TestOptions> Window, FakeStore Store) Make(
        OptionsWindowSettings? settings = null,
        Action<float>? preview = null,
        IOptionControls? controls = null)
    {
        var store = new FakeStore();
        var window = new OptionsWindow<TestOptions>(store, controls, settings)
            .Tab("display", VSync, Name)
            .Tab("audio", Volume(preview));
        return (window, store);
    }

    private static void Edit(OptionsWindow<TestOptions> window, Action<TestOptions> change)
    {
        change(window.Options);
        window.Edited();
    }

    [Fact]
    public void Apply_Is_Enabled_After_A_Change()
    {
        var (window, _) = Make();
        Assert.False(window.CanApply);

        window.Options.VSync = true;

        Assert.True(window.CanApply);
    }

    [Fact]
    public void Apply_Stores_The_Working_Copy_And_Raises_Applied()
    {
        var (window, store) = Make();
        TestOptions? before = null;
        TestOptions? after = null;
        window.Applied += (a, b) => (before, after) = (a, b);

        window.Options.VSync = true;
        window.Apply();

        Assert.True(store.Current.VSync);
        Assert.False(before!.VSync);
        Assert.True(after!.VSync);
        Assert.False(window.CanApply);
    }

    [Fact]
    public void Ok_Applies_And_Closes()
    {
        var (window, store) = Make();
        var closed = 0;
        window.Closed += () => closed++;
        window.Options.Name = "Ada";

        window.Ok();

        Assert.Equal("Ada", store.Current.Name);
        Assert.Equal(1, closed);
        Assert.False(window.IsOpen);
    }

    [Fact]
    public void Cancel_Stores_Nothing_And_Closes()
    {
        var (window, store) = Make();
        var cancelled = 0;
        var closed = 0;
        window.Cancelled += () => cancelled++;
        window.Closed += () => closed++;
        window.Options.Name = "Ada";

        window.Cancel();

        Assert.Equal("", store.Current.Name);
        Assert.Equal(1, cancelled);
        Assert.Equal(1, closed);
    }

    [Fact]
    public void Cancel_Undoes_Previews_With_The_Stored_Value()
    {
        var heard = new List<float>();
        var (window, _) = Make(preview: heard.Add);
        window.Options.Volume = 0.9f;

        window.Cancel();

        Assert.Equal(0.5f, Assert.Single(heard));
    }

    [Fact]
    public void Open_Reads_Live_Values_Through_Sections()
    {
        var store = new FakeStore();
        var section = new OptionsSection<TestOptions>("display", VSync) { OnOpen = o => o.Quality = "live" };
        var window = new OptionsWindow<TestOptions>(store).Section(section);

        Assert.Equal("live", window.Options.Quality);
        Assert.False(window.CanApply);
    }

    [Fact]
    public void Right_Click_Default_Goes_Into_The_Working_Copy_And_Previews()
    {
        var heard = new List<float>();
        var (window, _) = Make(preview: heard.Add);
        window.Options.Volume = 0.9f;

        window.Content();
        var context = new RowContextProbe(window);
        context.ResetRow("Volume");

        Assert.Equal(0.5f, window.Options.Volume);
        Assert.Equal(0.5f, Assert.Single(heard));
    }

    [Fact]
    public void Search_Hides_Rows_Whose_Label_Does_Not_Match()
    {
        var counter = new CountingControls();
        var (window, _) = Make(controls: counter);
        window.Query = "NAME";

        window.Content();

        Assert.Equal(1, counter.Rows);
    }

    [Fact]
    public void Search_Uses_The_Match_Function_From_The_Settings()
    {
        var counter = new CountingControls();
        var (window, _) = Make(new OptionsWindowSettings { Matches = (_, _) => true }, controls: counter);
        window.Query = "zzz";

        window.Content();

        Assert.Equal(2, counter.Rows);
    }

    [Fact]
    public void Search_Is_Kept_Per_Tab()
    {
        var (window, _) = Make();
        window.Query = "name";
        window.SelectedTab = 1;

        Assert.Equal("", window.Query);
        window.SelectedTab = 0;
        Assert.Equal("name", window.Query);
    }

    [Fact]
    public void Apply_Immediately_Stores_Every_Change()
    {
        var (window, store) = Make(new OptionsWindowSettings { ApplyImmediately = true });

        Edit(window, o => o.VSync = true);

        Assert.True(store.Current.VSync);
        Assert.False(window.CanApply);
    }

    [Fact]
    public void An_Undrawable_Row_Kind_Throws_And_Names_The_Kind()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore()).Tab("x", new UnknownRow("a", "A"));

        var error = Assert.Throws<InvalidOperationException>(() => window.Content());

        Assert.Contains("UnknownRow", error.Message);
    }

    [Fact]
    public void A_Registered_Custom_Row_Kind_Is_Drawn()
    {
        var drawn = 0;
        var window = new OptionsWindow<TestOptions>(new FakeStore())
            .Tab("x", new ColorRow("Color", "Colour"))
            .Draw<ColorRow>((row, context) =>
            {
                drawn++;
                return new Text(context.Options.Color + row.Id);
            });

        window.Content();

        Assert.Equal(1, drawn);
    }

    [Fact]
    public void A_Disabled_Row_Ignores_Right_Click()
    {
        var store = new FakeStore();
        var row = VSync with { Disabled = _ => true };
        var window = new OptionsWindow<TestOptions>(store).Tab("x", row);
        window.Options.VSync = true;

        new RowContextProbe(window).ResetRow("VSync");

        Assert.True(window.Options.VSync);
    }

    [Fact]
    public void A_Section_Confirmation_Counts_Down_And_Reverts()
    {
        var (window, store) = WithConfirm(out var kept);
        TestOptions? reverted = null;
        window.Reverted += o => reverted = o;
        window.Options.Quality = "low";
        window.Apply();
        Assert.NotNull(window.Confirm);

        window.Update(14f);
        Assert.Equal("low", store.Current.Quality);
        window.Update(1.5f);

        Assert.Null(window.Confirm);
        Assert.Equal("high", store.Current.Quality);
        Assert.Equal("high", window.Options.Quality);
        Assert.Equal("high", reverted!.Quality);
        Assert.False(kept());
    }

    [Fact]
    public void Keep_Ends_The_Confirmation_Without_Reverting()
    {
        var (window, store) = WithConfirm(out var kept);
        window.Options.Quality = "low";
        window.Apply();

        window.Confirm!.Keep();
        window.Update(60f);

        Assert.Null(window.Confirm);
        Assert.Equal("low", store.Current.Quality);
        Assert.True(kept());
    }

    private static (OptionsWindow<TestOptions>, FakeStore) WithConfirm(out Func<bool> kept)
    {
        var wasKept = false;
        kept = () => wasKept;
        var store = new FakeStore();
        var section = new OptionsSection<TestOptions>("display")
        {
            OnApplied = (previous, _) => previous.Quality == "high"
                ? new PendingConfirm<TestOptions>("keep", 15f, () => previous) { Keep = () => wasKept = true }
                : null,
        };
        return (new OptionsWindow<TestOptions>(store).Section(section), store);
    }

    /// <summary>Counts the rows a window draws.</summary>
    private sealed class CountingControls : IOptionControls
    {
        public int Rows { get; private set; }

        public UiView Toggle(ToggleControl control) => Count();

        public UiView Slider(SliderControl control) => Count();

        public UiView Dropdown<TValue>(DropdownControl<TValue> control) => Count();

        public UiView Text(TextControl control) => Count();

        public UiView Tabs(IReadOnlyList<string> labels, int selected, Action<int> change, UiView page) => page;

        public UiView Search(string query, string placeholder, Action<string> change) => new Text("");

        public UiView List(IReadOnlyList<UiView> rows) => new VStack();

        public UiView Frame(FrameControl control) => control.Content;

        public UiView Confirm(ConfirmControl control) => new Text("");

        private UiView Count()
        {
            Rows++;
            return new Text("");
        }
    }

    /// <summary>Reaches a row's right-click callback through a custom drawer, as a host's own view would.</summary>
    private sealed class RowContextProbe
    {
        private readonly Dictionary<string, Action> _resets = [];

        public RowContextProbe(OptionsWindow<TestOptions> window)
        {
            window.Draw<ToggleRow<TestOptions>>((row, c) => Capture(row.Id, c.Reset));
            window.Draw<SliderRow<TestOptions>>((row, c) => Capture(row.Id, c.Reset));
            window.SelectedTab = 0;
            window.Content();
            window.SelectedTab = 1;
            window.Content();
            window.SelectedTab = 0;
        }

        public void ResetRow(string id) => _resets[id]();

        private UiView Capture(string id, Action reset)
        {
            _resets[id] = reset;
            return new Text(id);
        }
    }
}
