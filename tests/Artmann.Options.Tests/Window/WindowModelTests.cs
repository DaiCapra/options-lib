using Artmann.Options.Tests.Support;

namespace Artmann.Options.Tests.Window;

/// <summary>What a view layer reads from the window: tabs, labels, buttons and the visible rows.</summary>
public sealed class WindowModelTests
{
    private static ToggleRow<TestOptions> VSync => Row.Toggle<TestOptions>("VSync", "V-sync", o => o.VSync, (o, v) => o.VSync = v);

    private static TextRow<TestOptions> Name => Row.Text<TestOptions>("Name", "Player name", o => o.Name, (o, v) => o.Name = v);

    private static SliderRow<TestOptions> Volume(Action<float>? preview = null) =>
        Row.Slider<TestOptions>("Volume", "Master volume", o => o.Volume, (o, v) => o.Volume = v, 0f, 1f, 0.5f, preview: preview);

    private static OptionsWindow<TestOptions> Make(OptionsWindowSettings? settings = null, FakeStore? store = null) =>
        new OptionsWindow<TestOptions>(store ?? new FakeStore(), settings)
            .Tab("display", VSync, Name)
            .Tab("audio", Volume());

    [Fact]
    public void Tab_Names_Keep_The_Order_Given_And_A_Tab_Of_The_Same_Name_Is_Added_To()
    {
        var window = Make().Tab("display", Row.Toggle<TestOptions>("Other", "Other", o => o.VSync, (o, v) => o.VSync = v));

        Assert.Equal(["display", "audio"], window.TabNames);
        Assert.Equal(["VSync", "Name", "Other"], window.VisibleRows().Select(c => c.Row.Id));
    }

    [Fact]
    public void Tab_Labels_Go_Through_The_Label_Lookup_And_Are_The_Same_List_Each_Call()
    {
        var suffix = "!";
        var window = Make(new OptionsWindowSettings { Label = key => key + suffix });

        var first = window.TabLabels();
        Assert.Equal(["display!", "audio!"], first);
        suffix = "?";

        Assert.Same(first, window.TabLabels());
        Assert.Equal(["display?", "audio?"], first);
        Assert.Equal(["display", "audio"], window.TabNames);
    }

    [Fact]
    public void Visible_Rows_Carry_The_Label_The_State_And_The_Working_Copy()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore(), new OptionsWindowSettings { Label = key => "<" + key + ">" })
            .Tab("x", VSync with { Disabled = o => o.Name == "off" }, Name);

        var rows = window.VisibleRows();

        Assert.Equal(["<V-sync>", "<Player name>"], rows.Select(c => c.Label));
        Assert.Equal([false, false], rows.Select(c => c.Disabled));
        Assert.All(rows, c => Assert.Same(window.Options, c.Options));

        window.Options.Name = "off";
        Assert.True(window.VisibleRows()[0].Disabled);
        Assert.False(window.VisibleRows()[1].Disabled);
    }

    [Fact]
    public void Visible_Rows_Are_The_Same_List_And_Contexts_Each_Call()
    {
        var window = Make();

        var list = window.VisibleRows();
        var first = list[0];

        Assert.Same(list, window.VisibleRows());
        Assert.Same(first, window.VisibleRows()[0]);
    }

    [Fact]
    public void A_New_Working_Copy_Reaches_The_Contexts()
    {
        var window = Make();
        window.VisibleRows();

        var replaced = new TestOptions { Name = "other" };
        window.Options = replaced;

        Assert.Same(replaced, window.VisibleRows()[0].Options);
    }

    [Fact]
    public void Changed_On_A_Row_Previews_And_Stores_At_Once_With_Apply_Immediately()
    {
        var heard = new List<float>();
        var store = new FakeStore();
        var window = new OptionsWindow<TestOptions>(store, new OptionsWindowSettings { ApplyImmediately = true })
            .Tab("audio", Volume(heard.Add));

        window.Options.Volume = 0.2f;
        window.VisibleRows()[0].Changed();

        Assert.Equal([0.2f], heard);
        Assert.Equal(0.2f, store.Current.Volume);
    }

    [Fact]
    public void Reset_On_A_Row_Without_A_Reset_Does_Nothing()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore()).Tab("x", new PlainRow("Plain", "Plain"));

        window.VisibleRows()[0].Reset();

        Assert.False(window.CanApply);
    }

    [Fact]
    public void The_Open_Tab_Decides_The_Buttons_And_The_Search()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore(), new OptionsWindowSettings { Search = false })
            .Tab("a", [VSync], buttons: [new TabButton("AButton", "A", () => { })])
            .Tab("b", [Name], buttons: [new TabButton("BButton", "B", () => { })], search: true);

        Assert.Equal(["AButton"], window.Buttons.Select(b => b.Id));
        Assert.False(window.HasSearch);

        window.SelectedTab = 1;

        Assert.Equal(["BButton"], window.Buttons.Select(b => b.Id));
        Assert.True(window.HasSearch);
    }

    [Fact]
    public void Search_Is_On_By_Default()
    {
        Assert.True(Make().HasSearch);
    }

    [Fact]
    public void A_Tab_May_Have_No_Rows()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore())
            .Tab("keys", buttons: [new TabButton("ResetKeys", "Reset", () => { })]);

        Assert.Equal(["keys"], window.TabNames);
        Assert.Empty(window.VisibleRows());
        Assert.False(window.HasSearch);
        Assert.Equal(["ResetKeys"], window.Buttons.Select(b => b.Id));
    }

    [Fact]
    public void A_Tab_Given_Only_A_Name_Is_Empty_Without_Search()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore()).Tab("empty");

        Assert.Equal(["empty"], window.TabNames);
        Assert.False(window.HasSearch);
    }

    [Fact]
    public void A_Tab_With_No_Rows_Can_Ask_For_Search()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore()).Tab("keys", search: true);

        Assert.True(window.HasSearch);
    }

    [Fact]
    public void A_Window_Without_Tabs_Has_Nothing_To_Show()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore());

        Assert.Empty(window.TabNames);
        Assert.Empty(window.TabLabels());
        Assert.Empty(window.VisibleRows());
        Assert.Empty(window.Buttons);
        Assert.False(window.HasSearch);
        Assert.Equal("", window.Query);
        window.Query = "ignored";
        window.SelectedTab = 3;
        Assert.Equal(0, window.SelectedTab);
    }

    [Fact]
    public void The_Selected_Tab_Is_Kept_Inside_The_Tabs()
    {
        var window = Make();

        window.SelectedTab = 9;
        Assert.Equal(1, window.SelectedTab);
        window.SelectedTab = -4;
        Assert.Equal(0, window.SelectedTab);
    }

    [Fact]
    public void The_Revision_Counts_Added_Tabs_And_Sections()
    {
        var window = new OptionsWindow<TestOptions>(new FakeStore());
        var start = window.Revision;

        window.Tab("a", VSync);
        var afterTab = window.Revision;
        window.Section(new OptionsSection<TestOptions>("b", Name));

        Assert.True(afterTab > start);
        Assert.True(window.Revision > afterTab);
    }

    [Fact]
    public void All_Rows_Cover_Every_Tab()
    {
        Assert.Equal(["VSync", "Name", "Volume"], Make().AllRows().Select(r => r.Id));
    }

    [Fact]
    public void Open_Clears_The_Searches_And_Goes_To_The_First_Tab()
    {
        var window = Make();
        window.Query = "name";
        window.SelectedTab = 1;
        window.Query = "vol";
        window.Options.Name = "edited";
        window.Cancel();
        Assert.False(window.IsOpen);

        window.Open();

        Assert.True(window.IsOpen);
        Assert.Equal(0, window.SelectedTab);
        Assert.Equal("", window.Query);
        window.SelectedTab = 1;
        Assert.Equal("", window.Query);
        Assert.Equal("", window.Options.Name);
    }

    [Fact]
    public void Apply_Compares_Against_What_The_Window_Showed_Not_What_Was_Stored()
    {
        var store = new FakeStore();
        var section = new OptionsSection<TestOptions>("display", VSync) { OnOpen = o => o.Quality = "live" };
        TestOptions? previous = null;
        var window = new OptionsWindow<TestOptions>(store).Section(section);
        window.Applied += (before, _) => previous = before;

        window.Options.VSync = true;
        window.Apply();

        Assert.Equal("live", previous!.Quality);
        Assert.Equal("live", store.Current.Quality);
    }

    [Fact]
    public void Apply_Then_Cancel_Does_Not_Undo_What_Was_Applied()
    {
        var store = new FakeStore();
        var window = Make(store: store);
        window.Options.Name = "Ada";
        window.Apply();

        window.Cancel();

        Assert.Equal("Ada", store.Current.Name);
    }

    [Fact]
    public void A_New_Confirmation_Keeps_The_One_Waiting()
    {
        var kept = 0;
        var section = new OptionsSection<TestOptions>("display", VSync)
        {
            OnApplied = (previous, _) => new PendingConfirm<TestOptions>("keep", 15f, () => previous) { Keep = () => kept++ },
        };
        var window = new OptionsWindow<TestOptions>(new FakeStore()).Section(section);
        window.Options.VSync = true;
        window.Apply();
        var first = window.Confirm;

        window.Options.VSync = false;
        window.Apply();

        Assert.Equal(1, kept);
        Assert.NotSame(first, window.Confirm);
    }

    [Fact]
    public void A_Confirmation_Without_Seconds_Uses_The_Window_Default()
    {
        var section = new OptionsSection<TestOptions>("display", VSync)
        {
            OnApplied = (previous, _) => new PendingConfirm<TestOptions>("keep", 0f, () => previous),
        };
        var window = new OptionsWindow<TestOptions>(new FakeStore(), new OptionsWindowSettings { ConfirmSeconds = 7f }).Section(section);
        window.Options.VSync = true;

        window.Apply();

        Assert.Equal(7f, window.Confirm!.SecondsLeft);
    }

    [Fact]
    public void Settings_Are_Reachable_By_A_View()
    {
        var settings = new OptionsWindowSettings { ApplyKey = "apply-it" };

        Assert.Same(settings, new OptionsWindow<TestOptions>(new FakeStore(), settings).Settings);
    }

    private sealed record PlainRow(string Id, string LabelKey) : OptionRow<TestOptions>(Id, LabelKey);
}
