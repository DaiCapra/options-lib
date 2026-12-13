# options-lib

[![Tests](https://github.com/DaiCapra/options-lib/actions/workflows/tests.yml/badge.svg?branch=master)](https://github.com/DaiCapra/options-lib/actions/workflows/tests.yml)

Player options for games on the Super engine: a stored options class, screen settings, and an options window built from rows.

```
git submodule add https://github.com/DaiCapra/options-lib lib/options-lib
```

Then reference `lib/options-lib/src/Artmann.Options/Artmann.Options.csproj`. Super is expected beside the game, or set `SuperRoot`.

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

Keep them in Super's `UserData` and act on changes:

```csharp
var store = new OptionsStore<MyOptions>(userData);     // MyOptions.json; null keeps them in memory
store.Watch(o => o.masterVolume, audio.SetMasterVolume);
store.Poll();                                          // runs the watchers once at start

var screen = new ScreenApplier();
screen.RestoreWindow(store.Current.screen, display);   // at start

// each frame
screen.Apply(store.Current.screen, graphics, inMenu: false);
```

The window is a list of rows. With nothing else given it draws with Super's own controls:

```csharp
var window = new OptionsWindow<MyOptions>(store)
    .Section(new ScreenSection<MyOptions>(o => o.screen, (o, s) => o.screen = s, () => display, store: store))
    .Tab("audio",
        Row.Slider<MyOptions>("MasterVolume", "Master volume", o => o.masterVolume, (o, v) => o.masterVolume = v,
            min: 0f, max: 1f, @default: 0.8f, format: v => $"{v:P0}", preview: audio.SetMasterVolume))
    .Tab("gameplay",
        Row.Toggle<MyOptions>("ScreenShake", "Screen shake", o => o.screenShake, (o, v) => o.screenShake = v, @default: true));

window.Open();

// each frame
window.Update(deltaSeconds);    // counts down "keep this display?"
UiView view = window.View();    // tabs, search, rows, Apply / Ok / Cancel
```

## Make it your own

Everything has a default, and each part can be replaced or left out.

```csharp
// Your own look: implement IOptionControls. Your own frame: draw Content() and call Apply, Ok and Cancel yourself.
var window = new OptionsWindow<MyOptions>(store, new MyControls(), new OptionsWindowSettings
{
    Label = localization.Get,        // row labels are keys
    ApplyImmediately = false,
});
UiView content = window.Content();
bool canApply = window.CanApply;

// A row kind of your own: a record and one registration.
public sealed record ColorRow(string Id, string LabelKey) : OptionRow<MyOptions>(Id, LabelKey);

window.Tab("player", new ColorRow("PlayerColor", "Colour"))
    .Draw<ColorRow>((row, context) => Swatches(context.Options.color, picked =>
    {
        context.Options.color = picked;
        context.Changed();
    }));

// A tab that is any view, with a button of its own.
window.Tab("keys", customView: KeybindingsView, buttons: [new TabButton("ResetKeys", "Reset", ResetKeys)]);

// Somewhere else to store them, and a step for old files.
var store = new OptionsStore<MyOptions>(new UserDataOptionsFile<MyOptions>(userData, migrate: json =>
{
    if (json["volume"] is not { } old)
    {
        return false;
    }

    json.Remove("volume");
    json["masterVolume"] = old;
    return true;
}));
```

An area with rows and hooks of its own (what to read when the window opens, what to do after Apply and on Cancel) is an `IOptionsSection<T>`; `ScreenSection<T>` is one.
