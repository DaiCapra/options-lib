using Super.Ui;

namespace Artmann.Options.Super;

/// <summary>What every drawn row has: its id, label, state and the callback for right click.</summary>
public interface IRowControl
{
    /// <summary>The id the drawn control gets.</summary>
    string Id { get; }

    /// <summary>The label text.</summary>
    string Label { get; }

    /// <summary>Whether the row is turned off.</summary>
    bool Disabled { get; }

    /// <summary>Sets the row's default. Call it on right click, unless <see cref="Disabled"/>.</summary>
    Action Reset { get; }
}

/// <summary>A labelled on or off row.</summary>
public sealed record ToggleControl(string Id, string Label, bool Disabled, bool Value, Action<bool> Change, Action Reset) : IRowControl;

/// <summary>A labelled slider row, with the formatted value for the text beside it.</summary>
public sealed record SliderControl(
    string Id,
    string Label,
    bool Disabled,
    float Min,
    float Max,
    float Step,
    float Value,
    string ValueText,
    Action<float> Change,
    Action Reset) : IRowControl;

/// <summary>A labelled row to pick one of several values.</summary>
public sealed record DropdownControl<TValue>(
    string Id,
    string Label,
    bool Disabled,
    TValue Value,
    IReadOnlyList<Choice<TValue>> Choices,
    Action<TValue> Change,
    Action Reset) : IRowControl;

/// <summary>A labelled row with a line of text.</summary>
public sealed record TextControl(
    string Id,
    string Label,
    bool Disabled,
    string Placeholder,
    string Value,
    Action<string> Change,
    Action Reset) : IRowControl;

/// <summary>A button of the window's frame.</summary>
public sealed record FrameButton(string Id, string Label, Action Click, bool Enabled);

/// <summary>What the window's frame holds: the content, then the buttons, extras of the tab first.</summary>
public sealed record FrameControl(UiView Content, IReadOnlyList<FrameButton> Buttons);

/// <summary>The question to keep a change, with the seconds left before it's undone.</summary>
public sealed record ConfirmControl(string Message, int SecondsLeft, string KeepLabel, string RevertLabel, Action Keep, Action Revert);

/// <summary>
/// How the window looks. It knows nothing of themes: a game implements it with its own controls, or uses
/// <see cref="PlainOptionControls"/>. A row kind of the game's own is drawn with <c>OptionsView.Draw</c>, not here.
/// </summary>
public interface IOptionControls
{
    /// <summary>A labelled on or off row.</summary>
    UiView Toggle(ToggleControl control);

    /// <summary>A labelled slider row with its value text.</summary>
    UiView Slider(SliderControl control);

    /// <summary>A labelled row to pick one value of a list.</summary>
    UiView Dropdown<TValue>(DropdownControl<TValue> control);

    /// <summary>A labelled row with a line of text.</summary>
    UiView Text(TextControl control);

    /// <summary>
    /// The tab bar over the page of the selected tab. <paramref name="selected"/> is -1 while a shared search shows
    /// its matches: the page is theirs then, and no tab is the open one.
    /// </summary>
    UiView Tabs(IReadOnlyList<string> labels, int selected, Action<int> change, UiView page);

    /// <summary>The search bar.</summary>
    UiView Search(string query, string placeholder, Action<string> change);

    /// <summary>The scrolled list of rows.</summary>
    UiView List(IReadOnlyList<UiView> rows);

    /// <summary>A page of rows: the list, with the search bar over it when the tab has one (null when it has none).</summary>
    UiView Page(UiView? search, UiView list);

    /// <summary>The search bar shared by every tab, over the tabs.</summary>
    UiView SharedSearch(UiView search, UiView tabs) => new VStack(HorizontalAlignment.Leading, 8f) { search, tabs };

    /// <summary>The name of a tab over its matches of a shared search.</summary>
    UiView Heading(string label) => new Text(label);

    /// <summary>What shows when a shared search finds nothing.</summary>
    UiView NoMatches(string text) => new Text(text);

    /// <summary>What shows when the window has no tabs.</summary>
    UiView Empty();

    /// <summary>The frame round the content, with its buttons. Only used by <c>OptionsView.View</c>.</summary>
    UiView Frame(FrameControl control);

    /// <summary>The prompt to keep a change or let it revert. Only used by <c>OptionsView.View</c>.</summary>
    UiView Confirm(ConfirmControl control);

    /// <summary>The prompt over the frame while a change waits to be kept. Only used by <c>OptionsView.View</c>.</summary>
    UiView Overlay(UiView frame, UiView prompt);
}
