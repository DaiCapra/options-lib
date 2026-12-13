using System.Text.Json.Nodes;
using Artmann.Options.Tests.Support;

namespace Artmann.Options.Tests.Store;

public sealed class JsonOptionsFileTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "options-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    private string PathOf(string name = "Sample.json") => Path.Combine(_folder, name);

    [Fact]
    public void Save_Round_Trips_Through_A_Second_File()
    {
        new JsonOptionsFile<Sample>(PathOf())
            .Save(new Sample { volume = 2, name = "x", mode = Mode.Large, numbers = [1, 2], inner = new Inner { depth = 7 } });

        var loaded = new JsonOptionsFile<Sample>(PathOf()).Load();

        Assert.Equal(2, loaded.volume);
        Assert.Equal("x", loaded.name);
        Assert.Equal(Mode.Large, loaded.mode);
        Assert.Equal([1, 2], loaded.numbers);
        Assert.Equal(7, loaded.inner.depth);
    }

    [Fact]
    public void Save_Writes_Indented_JSON_With_Fields_And_Makes_The_Folder()
    {
        new JsonOptionsFile<Sample>(PathOf()).Save(new Sample { volume = 3 });

        var text = File.ReadAllText(PathOf());
        Assert.Contains("\"volume\": 3", text);
        Assert.Contains(Environment.NewLine, text);
        Assert.False(File.Exists(PathOf() + ".tmp"));
    }

    [Fact]
    public void A_Missing_File_Gives_The_Defaults_And_Writes_Nothing()
    {
        Assert.Equal(5, new JsonOptionsFile<Sample>(PathOf()).Load().volume);
        Assert.False(Directory.Exists(_folder));
    }

    [Fact]
    public void Load_Gives_A_Fresh_Object_Each_Time()
    {
        var file = new JsonOptionsFile<Sample>(PathOf());
        file.Save(new Sample());

        file.Load().volume = 99;

        Assert.Equal(5, file.Load().volume);
        Assert.NotSame(file.Load(), file.Load());
    }

    [Fact]
    public void Save_Does_Not_Keep_The_Value()
    {
        var file = new JsonOptionsFile<Sample>(PathOf());
        var value = new Sample { numbers = [1] };
        file.Save(value);
        value.numbers.Add(2);

        Assert.Single(file.Load().numbers);
    }

    [Fact]
    public void An_Unreadable_File_Is_Set_Aside_And_The_Defaults_Used()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(PathOf(), "{ not json");
        Exception? failure = null;
        var file = new JsonOptionsFile<Sample>(PathOf(), loadFailed: e => failure = e);

        Assert.Equal(5, file.Load().volume);

        Assert.NotNull(failure);
        Assert.False(File.Exists(PathOf()));
        Assert.Equal("{ not json", File.ReadAllText(PathOf() + ".broken"));
    }

    [Fact]
    public void A_File_Of_Another_Shape_Is_Set_Aside()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(PathOf(), "[1, 2]");
        var failures = 0;

        Assert.Equal(5, new JsonOptionsFile<Sample>(PathOf(), loadFailed: _ => failures++).Load().volume);

        Assert.Equal(1, failures);
        Assert.True(File.Exists(PathOf() + ".broken"));
    }

    [Fact]
    public void The_Next_Save_After_A_Broken_File_Keeps_The_Broken_One()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(PathOf(), "oops");
        var file = new JsonOptionsFile<Sample>(PathOf());

        file.Save(file.Load());

        Assert.Equal("oops", File.ReadAllText(PathOf() + ".broken"));
        Assert.Equal(5, file.Load().volume);
    }

    [Fact]
    public void Store_Over_A_File_Saves_And_Reloads()
    {
        var store = new OptionsStore<Sample>(PathOf());
        var edit = store.Edit();
        edit.volume = 12;
        store.Apply(edit);

        Assert.Equal(12, new OptionsStore<Sample>(PathOf()).Current.volume);
    }

    [Fact]
    public void Migration_Moves_A_Renamed_Field_And_Writes_It_Back()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(PathOf(), "{ \"volume\": 6 }");

        var file = new JsonOptionsFile<Renamed>(PathOf(), json =>
        {
            if (json.ContainsKey("volume"))
            {
                json["loudness"] = json["volume"]!.DeepClone();
                json.Remove("volume");
                return true;
            }

            return false;
        });

        Assert.Equal(6, file.Load().loudness);
        var written = JsonNode.Parse(File.ReadAllText(PathOf()))!.AsObject();
        Assert.False(written.ContainsKey("volume"));
        Assert.Equal(6, (int)written["loudness"]!);
        Assert.False(File.Exists(PathOf() + ".tmp"));
    }

    [Fact]
    public void Migration_Runs_Once()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(PathOf(), "{\"loudness\":3}");
        var runs = 0;
        var file = new JsonOptionsFile<Renamed>(PathOf(), _ =>
        {
            runs++;
            return false;
        });

        file.Load();
        file.Load();

        Assert.Equal(1, runs);
    }

    [Fact]
    public void Migration_Returning_False_Leaves_The_File()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(PathOf(), "{\"loudness\":3}");
        DateTime before = File.GetLastWriteTimeUtc(PathOf());

        Assert.False(OptionsMigration.Run(PathOf(), _ => false));

        Assert.Equal("{\"loudness\":3}", File.ReadAllText(PathOf()));
        Assert.Equal(before, File.GetLastWriteTimeUtc(PathOf()));
    }

    [Fact]
    public void Migration_Is_Skipped_Without_A_File()
    {
        bool called = false;
        var file = new JsonOptionsFile<Renamed>(PathOf(), _ =>
        {
            called = true;
            return true;
        });

        Assert.Equal(1, file.Load().loudness);
        Assert.False(called);
        Assert.False(Directory.Exists(_folder));
    }

    [Fact]
    public void Migration_Is_Skipped_For_An_Unparsable_File()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(PathOf(), "{ not json");
        bool called = false;

        Assert.False(OptionsMigration.Run(PathOf(), _ =>
        {
            called = true;
            return true;
        }));
        Assert.False(called);
    }
}
