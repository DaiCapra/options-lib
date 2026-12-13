# options-lib

[![Tests](https://github.com/DaiCapra/options-lib/actions/workflows/tests.yml/badge.svg?branch=master)](https://github.com/DaiCapra/options-lib/actions/workflows/tests.yml)

Player options for games: a stored options class, screen settings, and an options window as a model of rows that any engine, or none, can draw.

```
git submodule add https://github.com/DaiCapra/options-lib lib/options-lib
```

Reference `lib/options-lib/src/Artmann.Options/Artmann.Options.csproj`. It has no engine in it. `Artmann.Options.Super` has the Super adapter (`SuperScreen`, `UserDataOptionsFile`, `OptionsView`, `PlainOptionControls`): reference `lib/options-lib/src/Artmann.Options.Super/Artmann.Options.Super.csproj` too, with Super beside the game, or set `SuperRoot`.

## Use

The options are a class of your own, with public fields:

```csharp
using Artmann.Options;

public sealed class MyOptions
{
    public ScreenOptions screen = new();   // window, VSync, frame cap, render scale
    public float masterVolume = 0.8f;
    public bool screenShake = true;
}
```

Keep them in a JSON file and act on changes. The screen is the game's own `IScreen`: its window and frame settings.

```csharp
var store = new OptionsStore<MyOptions>(Path.Combine(saveFolder, "MyOptions.json"));   // null keeps them in memory
store.Watch(o => o.masterVolume, audio.SetMasterVolume);
store.Poll();                                          // runs the watchers once at start

IScreen screen = new MyScreen();                       // implements IScreen over your engine's window
var applier = new ScreenApplier();
applier.RestoreWindow(store.Current.screen, screen);   // at start

// each frame
applier.Apply(store.Current.screen, screen, inMenu: false);
```
