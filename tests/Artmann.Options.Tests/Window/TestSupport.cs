using System.Numerics;
using Super;
using Super.Testing;
using Super.Ui;

namespace Artmann.Options.Tests.Window;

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

/// <summary>A game that shows whatever view a test gives it.</summary>
public sealed class ViewGame : IGame
{
    public Func<UiView?> Screen { get; set; } = () => null;

    public void Update(GameTime time)
    {
    }

    public UiView? Ui => Screen();

    public static HeadlessRun<ViewGame> Show(Func<UiView?> screen)
    {
        var run = HeadlessGame.Create<ViewGame>(1);
        run.Game.Screen = screen;
        run.Ticks(1);
        return run;
    }

    public static Vector2 Middle(UiRect frame) => new(frame.X + frame.Width / 2f, frame.Y + frame.Height / 2f);

    public static void Click(HeadlessRun<ViewGame> run, Vector2 at)
    {
        run.Input.MoveMouse(at);
        run.Ticks(1);
        run.Input.Hold(MouseButton.Left);
        run.Ticks(1);
        run.Input.Release(MouseButton.Left);
        run.Ticks(2);
    }

    public static void Click(HeadlessRun<ViewGame> run, string id) => Click(run, Middle(run.Element(id).Frame));
}
