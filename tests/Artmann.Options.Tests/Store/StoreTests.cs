using System.Text.Json.Nodes;
using Super;
using Xunit;

namespace Artmann.Options.Tests.Store;

public enum Mode
{
    Small,
    Large,
}

public sealed class Inner
{
    public int depth = 1;
}

public sealed class Sample
{
    public int volume = 5;
    public string name = "a";
    public Mode mode = Mode.Small;
    public List<int> numbers = [];
    public Inner inner = new();
}

public sealed class Renamed
{
    public int loudness = 1;
}

public sealed class FailingFile : IOptionsFile<Sample>
{
    public Sample Load() => new();

    public void Save(Sample value) => throw new IOException("disk full");
}

public sealed class StoreTests
{
    private static OptionsStore<Sample> NewStore() => new(new MemoryOptionsFile<Sample>());

    [Fact]
    public void Apply_Stores_A_Copy()
    {
        var store = NewStore();
        var edit = store.Edit();
        edit.volume = 9;
        edit.numbers.Add(1);

        store.Apply(edit);
        edit.volume = 1;
        edit.numbers.Add(2);

        Assert.Equal(9, store.Current.volume);
        Assert.Single(store.Current.numbers);
    }

    [Fact]
    public void Edit_Does_Not_Change_Current()
    {
        var store = NewStore();
        store.Edit().volume = 8;
        Assert.Equal(5, store.Current.volume);
    }

    [Fact]
    public void Apply_Raises_Changed_With_Previous_And_Current()
    {
        var store = NewStore();
        var before = store.Current;
        Sample? a = null;
        Sample? b = null;
        store.Changed += (x, y) => { a = x; b = y; };

        var edit = store.Edit();
        edit.volume = 2;
        store.Apply(edit);

        Assert.Same(before, a);
        Assert.Same(store.Current, b);
        Assert.Equal(5, a!.volume);
        Assert.Equal(2, b!.volume);
    }

    [Fact]
    public void Apply_Saves_To_The_File()
    {
        var file = new MemoryOptionsFile<Sample>();
        var store = new OptionsStore<Sample>(file);
        var edit = store.Edit();
        edit.volume = 3;
        store.Apply(edit);

        Assert.Equal(1, file.SaveCount);
        Assert.Equal(3, file.Load().volume);
    }

    [Fact]
    public void Save_Writes_An_In_Place_Change()
    {
        var file = new MemoryOptionsFile<Sample>();
        var store = new OptionsStore<Sample>(file);
        Sample? a = null;
        Sample? b = null;
        store.Changed += (x, y) => { a = x; b = y; };

        store.Current.volume = 7;
        store.Save();

        Assert.Equal(7, file.Load().volume);
        Assert.Same(a, b);
    }

    [Fact]
    public void Current_Loads_From_The_File()
    {
        var store = new OptionsStore<Sample>(new MemoryOptionsFile<Sample>(new Sample { volume = 4 }));
        Assert.Equal(4, store.Current.volume);
    }

    [Fact]
    public void Same_Compares_Values()
    {
        var store = NewStore();
        Assert.True(store.Same(store.Current, store.Edit()));
        var edit = store.Edit();
        edit.name = "b";
        Assert.False(store.Same(store.Current, edit));
    }

    [Fact]
    public void Watcher_Runs_First_On_Poll()
    {
        var store = NewStore();
        var seen = new List<int>();
        store.Watch(o => o.volume, seen.Add);

        store.Poll();
        store.Poll();

        Assert.Equal([5], seen);
    }

    [Fact]
    public void Watcher_Runs_Only_On_A_Change()
    {
        var store = NewStore();
        var seen = new List<int>();
        store.Watch(o => o.volume, seen.Add);
        store.Poll();

        var same = store.Edit();
        store.Apply(same);
        var edit = store.Edit();
        edit.volume = 6;
        store.Apply(edit);

        Assert.Equal([5, 6], seen);
    }

    [Fact]
    public void Watcher_Sees_An_In_Place_Change_On_Save()
    {
        var store = NewStore();
        var seen = new List<int>();
        store.Watch(o => o.volume, seen.Add);
        store.Poll();

        store.Current.volume = 2;
        store.Save();

        Assert.Equal([5, 2], seen);
    }

    [Fact]
    public void Poll_Finds_A_Change_Made_Without_Save()
    {
        var store = NewStore();
        var seen = new List<int>();
        store.Watch(o => o.volume, seen.Add);
        store.Poll();

        store.Current.volume = 3;
        store.Poll();

        Assert.Equal([5, 3], seen);
    }

    [Fact]
    public void Disposed_Watcher_Stops()
    {
        var store = NewStore();
        var seen = new List<int>();
        var watch = store.Watch(o => o.volume, seen.Add);
        store.Poll();
        watch.Dispose();

        var edit = store.Edit();
        edit.volume = 1;
        store.Apply(edit);

        Assert.Equal([5], seen);
    }

    [Fact]
    public void Forget_Runs_Every_Watcher_Again()
    {
        var store = NewStore();
        int volumes = 0;
        int names = 0;
        store.Watch(o => o.volume, _ => volumes++);
        store.Watch(o => o.name, _ => names++);
        store.Poll();
        store.Poll();
        Assert.Equal((1, 1), (volumes, names));

        store.Forget();
        store.Poll();

        Assert.Equal((2, 2), (volumes, names));
    }

    [Fact]
    public void Failing_File_Raises_SaveFailed_And_Does_Not_Throw()
    {
        var store = new OptionsStore<Sample>(new FailingFile());
        Exception? failure = null;
        bool saved = false;
        Sample? changedTo = null;
        store.SaveFailed += e => failure = e;
        store.Saved += () => saved = true;
        store.Changed += (_, c) => changedTo = c;

        var edit = store.Edit();
        edit.volume = 1;
        store.Apply(edit);
        store.Save();

        Assert.IsType<IOException>(failure);
        Assert.False(saved);
        Assert.Equal(1, store.Current.volume);
        Assert.NotNull(changedTo);
    }

    [Fact]
    public void Saved_Is_Raised_After_A_Save()
    {
        var store = NewStore();
        int saved = 0;
        store.Saved += () => saved++;
        store.Save();
        store.Apply(store.Edit());
        Assert.Equal(2, saved);
    }

    [Fact]
    public void Null_UserData_Keeps_Options_In_Memory()
    {
        var store = new OptionsStore<Sample>((UserData?)null);
        Assert.Equal(5, store.Current.volume);
    }
}

public sealed class JsonOptionsCopierTests
{
    private readonly JsonOptionsCopier<Sample> _copier = new();

    [Fact]
    public void Copy_Shares_No_List_Or_Nested_Object()
    {
        var a = new Sample { mode = Mode.Large, numbers = [1, 2], inner = new Inner { depth = 4 } };
        var b = _copier.Copy(a);

        Assert.Equal(Mode.Large, b.mode);
        Assert.Equal([1, 2], b.numbers);
        Assert.Equal(4, b.inner.depth);
        b.numbers.Add(3);
        b.inner.depth = 9;
        Assert.Equal(2, a.numbers.Count);
        Assert.Equal(4, a.inner.depth);
    }

    [Fact]
    public void Same_Is_True_For_Equal_Values()
    {
        Assert.True(_copier.Same(new Sample { numbers = [1] }, new Sample { numbers = [1] }));
    }

    [Fact]
    public void Same_Is_False_For_A_Difference()
    {
        Assert.False(_copier.Same(new Sample { numbers = [1] }, new Sample { numbers = [2] }));
        Assert.False(_copier.Same(new Sample(), new Sample { mode = Mode.Large }));
        Assert.False(_copier.Same(new Sample(), new Sample { inner = new Inner { depth = 2 } }));
    }
}

public sealed class MemoryOptionsFileTests
{
    [Fact]
    public void Load_Gives_Defaults_When_Empty()
    {
        Assert.Equal(5, new MemoryOptionsFile<Sample>().Load().volume);
    }

    [Fact]
    public void Save_Keeps_A_Copy()
    {
        var file = new MemoryOptionsFile<Sample>();
        var value = new Sample { volume = 2 };
        file.Save(value);
        value.volume = 8;

        Assert.Equal(2, file.Load().volume);
        Assert.Equal(1, file.SaveCount);
    }

    [Fact]
    public void Load_Gives_A_Fresh_Copy_Each_Time()
    {
        var file = new MemoryOptionsFile<Sample>(new Sample { volume = 3 });
        file.Load().volume = 9;
        Assert.Equal(3, file.Load().volume);
    }
}

public sealed class UserDataOptionsFileTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "options-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    private UserData NewUserData() => new(_folder, TextWriter.Null);

    [Fact]
    public void Save_Round_Trips_Through_A_Second_UserData()
    {
        var file = new UserDataOptionsFile<Sample>(NewUserData());
        file.Save(new Sample { volume = 2, name = "x", mode = Mode.Large, numbers = [1, 2], inner = new Inner { depth = 7 } });

        var loaded = new UserDataOptionsFile<Sample>(NewUserData()).Load();

        Assert.Equal(2, loaded.volume);
        Assert.Equal("x", loaded.name);
        Assert.Equal(Mode.Large, loaded.mode);
        Assert.Equal([1, 2], loaded.numbers);
        Assert.Equal(7, loaded.inner.depth);
    }

    [Fact]
    public void Save_Does_Not_Share_Lists_With_The_Value()
    {
        var userData = NewUserData();
        var file = new UserDataOptionsFile<Sample>(userData);
        var value = new Sample { numbers = [1] };
        file.Save(value);
        value.numbers.Add(2);

        Assert.Single(userData.Get<Sample>().numbers);
    }

    [Fact]
    public void Save_Of_The_Shared_Instance_Writes_It()
    {
        var userData = NewUserData();
        var file = new UserDataOptionsFile<Sample>(userData);
        var shared = userData.Get<Sample>();
        shared.volume = 11;
        file.Save(shared);

        Assert.Equal(11, new UserDataOptionsFile<Sample>(NewUserData()).Load().volume);
    }

    [Fact]
    public void Load_Gives_A_Copy_Not_The_Shared_Instance()
    {
        var userData = NewUserData();
        var file = new UserDataOptionsFile<Sample>(userData);
        file.Load().volume = 99;
        Assert.Equal(5, userData.Get<Sample>().volume);
    }

    [Fact]
    public void Store_Over_UserData_Saves_And_Reloads()
    {
        var store = new OptionsStore<Sample>(NewUserData());
        var edit = store.Edit();
        edit.volume = 12;
        store.Apply(edit);

        Assert.Equal(12, new OptionsStore<Sample>(NewUserData()).Current.volume);
    }

    [Fact]
    public void Migration_Moves_A_Renamed_Field_And_Writes_It_Back()
    {
        Directory.CreateDirectory(_folder);
        string path = Path.Combine(_folder, "Renamed.json");
        File.WriteAllText(path, "{ \"volume\": 6 }");

        var file = new UserDataOptionsFile<Renamed>(NewUserData(), json =>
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
        var written = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        Assert.False(written.ContainsKey("volume"));
        Assert.Equal(6, (int)written["loudness"]!);
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void Migration_Returning_False_Leaves_The_File()
    {
        Directory.CreateDirectory(_folder);
        string path = Path.Combine(_folder, "Renamed.json");
        File.WriteAllText(path, "{\"loudness\":3}");
        DateTime before = File.GetLastWriteTimeUtc(path);

        Assert.False(OptionsMigration.Run(NewUserData(), typeof(Renamed), _ => false));

        Assert.Equal("{\"loudness\":3}", File.ReadAllText(path));
        Assert.Equal(before, File.GetLastWriteTimeUtc(path));
    }

    [Fact]
    public void Migration_Is_Skipped_Without_A_File()
    {
        bool called = false;
        var file = new UserDataOptionsFile<Renamed>(NewUserData(), _ =>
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
        File.WriteAllText(Path.Combine(_folder, "Renamed.json"), "{ not json");
        bool called = false;

        Assert.False(OptionsMigration.Run(NewUserData(), typeof(Renamed), _ =>
        {
            called = true;
            return true;
        }));
        Assert.False(called);
    }
}
