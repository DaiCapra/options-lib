namespace Artmann.Options.Tests.Support;

public sealed class TestOptions
{
    public bool VSync { get; set; }

    public float Volume { get; set; } = 0.5f;

    public string Name { get; set; } = "";

    public string Quality { get; set; } = "high";

    public string Color { get; set; } = "red";
}

/// <summary>A store in memory, with copy and compare by hand.</summary>
public sealed class FakeStore : IOptionsStore<TestOptions>
{
    public TestOptions Current { get; private set; } = new();

    public int Saves { get; private set; }

    public event Action<TestOptions, TestOptions>? Changed;

    public TestOptions Edit() => Copy(Current);

    public TestOptions Copy(TestOptions v) => new()
    {
        VSync = v.VSync,
        Volume = v.Volume,
        Name = v.Name,
        Quality = v.Quality,
        Color = v.Color,
    };

    public bool Same(TestOptions a, TestOptions b) =>
        a.VSync == b.VSync && a.Volume == b.Volume && a.Name == b.Name && a.Quality == b.Quality && a.Color == b.Color;

    public void Apply(TestOptions value)
    {
        var old = Current;
        Current = Copy(value);
        Saves++;
        Changed?.Invoke(old, Current);
    }

    public void Save() => Saves++;
}

/// <summary>A game's options with the screen options inside.</summary>
public sealed class GameOptions
{
    public ScreenOptions screen { get; set; } = new();

    public bool other { get; set; }
}
