using System.Text.Json.Nodes;
using Artmann.Options.Tests.Support;
using Super;

namespace Artmann.Options.Super.Tests.Store;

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
        var store = new OptionsStore<Sample>(new UserDataOptionsFile<Sample>(NewUserData()));
        var edit = store.Edit();
        edit.volume = 12;
        store.Apply(edit);

        Assert.Equal(12, new OptionsStore<Sample>(new UserDataOptionsFile<Sample>(NewUserData())).Current.volume);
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

        Assert.False(UserDataMigration.Run(NewUserData(), typeof(Renamed), _ => false));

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

        Assert.False(UserDataMigration.Run(NewUserData(), typeof(Renamed), _ =>
        {
            called = true;
            return true;
        }));
        Assert.False(called);
    }

    [Fact]
    public void The_File_Is_The_One_UserData_Keeps_For_The_Type()
    {
        var userData = NewUserData();
        var file = new UserDataOptionsFile<Sample>(userData);
        file.Save(new Sample { volume = 4 });

        Assert.True(File.Exists(Path.Combine(_folder, "Sample.json")));
        Assert.Equal(4, userData.Get<Sample>().volume);
    }

    [Fact]
    public void A_Migration_Of_A_Bigger_File_Class_Runs_Before_The_First_Get()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "Renamed.json"), "{ \"volume\": 6 }");
        var userData = NewUserData();

        var changed = UserDataMigration.Run(userData, typeof(Renamed), json =>
        {
            json["loudness"] = json["volume"]!.DeepClone();
            json.Remove("volume");
            return true;
        });

        Assert.True(changed);
        Assert.Equal(6, userData.Get<Renamed>().loudness);
    }
}
