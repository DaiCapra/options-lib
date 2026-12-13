using Artmann.Options.Tests.Support;
using Xunit;

namespace Artmann.Options.Tests.Store;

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
    public void Null_Path_Keeps_Options_In_Memory()
    {
        var store = new OptionsStore<Sample>((string?)null);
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
