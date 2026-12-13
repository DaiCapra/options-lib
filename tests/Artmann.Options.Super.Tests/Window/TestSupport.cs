using System.Numerics;
using Super;
using Super.Testing;
using Super.Ui;

namespace Artmann.Options.Super.Tests.Window;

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
