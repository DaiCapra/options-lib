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
    public string color = "blue";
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

The window is a model: tabs of rows, a working copy, Apply, Ok and Cancel. A view of your engine draws it each frame:

```csharp
var window = new OptionsWindow<MyOptions>(store)
    .Section(new ScreenSection<MyOptions>(o => o.screen, (o, s) => o.screen = s, () => screen, store: store))
    .Tab("audio",
        Row.Slider<MyOptions>("MasterVolume", "Master volume", o => o.masterVolume, (o, v) => o.masterVolume = v,
            min: 0f, max: 1f, @default: 0.8f, format: v => $"{v:P0}", preview: audio.SetMasterVolume))
    .Tab("gameplay",
        Row.Toggle<MyOptions>("ScreenShake", "Screen shake", o => o.screenShake, (o, v) => o.screenShake = v, @default: true));

window.Open();

// each frame
window.Update(deltaSeconds);                          // counts down "keep this display?"
IReadOnlyList<string> tabs = window.TabLabels();      // draw them; window.SelectedTab = i on a click
foreach (RowContext<MyOptions> row in window.VisibleRows())
{
    // row.Row is a ToggleRow, SliderRow, DropdownRow or TextRow; row.Label, row.Disabled and row.Options
    // say how to draw it. Edit row.Options, then call row.Changed(); row.Reset() sets the default.
}
// Buttons call window.Apply(), window.Ok() and window.Cancel(); window.Confirm is the pending question.
```

With Super, `SuperScreen` is the screen, `UserDataOptionsFile` keeps the options in `UserData`, and `OptionsView` draws the window with Super's own controls:

```csharp
using Artmann.Options.Super;

var screen = new SuperScreen(display, graphics);                              // GameDisplay and Graphics
var store = new OptionsStore<MyOptions>(new UserDataOptionsFile<MyOptions>(userData));   // MyOptions.json

var view = new OptionsView<MyOptions>(window);
UiView ui = view.View();                                                      // tabs, search, rows, Apply / Ok / Cancel
```

## Make it your own

Everything has a default, and each part can be replaced or left out.

```csharp
// Your own engine: implement IScreen (window mode, size, monitors, SetMode, VSync, frame cap, render scale).
public sealed class MyScreen : IScreen { /* ... */ }

// Another place to store them, and a step for old files.
var file = new JsonOptionsFile<MyOptions>(path, migrate: json =>
{
    if (json["volume"] is not { } old)
    {
        return false;
    }

    json.Remove("volume");
    json["masterVolume"] = old;
    return true;
}, loadFailed: error => log.Warn(error.Message));   // an unreadable file is kept as MyOptions.json.broken
var store = new OptionsStore<MyOptions>(file);

// A default that depends on the other options.
Row.Dropdown<MyOptions, string>("Color", "Colour", o => o.color, (o, v) => o.color = v, choices, @default: "blue",
    defaultOf: o => o.screenShake ? "red" : "blue");

// With Super: your own look is an IOptionControls. Your own frame is view.Content() with Apply, Ok and Cancel
// called from your buttons.
var view = new OptionsView<MyOptions>(window, new MyControls());
UiView content = view.Content();
bool canApply = window.CanApply;

// A row kind of your own: a record and one registration.
public sealed record ColorRow(string Id, string LabelKey) : OptionRow<MyOptions>(Id, LabelKey);

window.Tab("player", new ColorRow("PlayerColor", "Colour"));
view.Draw<ColorRow>((row, context) => Swatches(context.Options.color, picked =>
{
    context.Options.color = picked;
    context.Changed();
}));

// A tab that is any view, with a button of its own.
view.Tab("keys", customView: KeybindingsView, buttons: [new TabButton("ResetKeys", "Reset", ResetKeys)]);

// A game whose UserData class wraps the options in a bigger file migrates that file.
UserDataMigration.Run(userData, typeof(MyGameFile), json => RenameVolume(json));
```

An area with rows and hooks of its own (what to read when the window opens, what to do after Apply and on Cancel) is an `IOptionsSection<T>`; `ScreenSection<T>` is one.
