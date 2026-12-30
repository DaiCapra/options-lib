using Super.Ui;

namespace Artmann.Options.Super;

/// <summary>The default controls, on Super's own toggle, slider, picker, text field, tab view and button.</summary>
public sealed class PlainOptionControls : IOptionControls
{
    private readonly PlainOptionControlsSettings _settings;

    /// <summary>Plain controls with default sizes, or the given ones.</summary>
    public PlainOptionControls(PlainOptionControlsSettings? settings = null)
    {
        _settings = settings ?? new PlainOptionControlsSettings();
    }

    /// <inheritdoc />
    public UiView Toggle(ToggleControl control)
    {
        var toggle = new Toggle(control.Label, control.Value, control.Change, control.Disabled).Id(control.Id);
        return Reset(toggle, control).Frame(width: _settings.RowWidth);
    }

    /// <inheritdoc />
    public UiView Slider(SliderControl control)
    {
        var slider = new Slider(control.Value, control.Change, control.Min, control.Max)
        {
            Step = control.Step,
            Label = control.Label,
            Disabled = control.Disabled,
        }.Id(control.Id);
        var row = new HStack(VerticalAlignment.Center, _settings.Spacing)
        {
            new Text(control.Label).LineLimit(1).Frame(width: _settings.LabelWidth, alignment: Alignment.Leading),
            slider.Frame(maxWidth: UiExtensions.Infinity),
            new Text(control.ValueText).LineLimit(1)
                .Frame(width: _settings.ValueWidth, alignment: Alignment.Trailing)
                .Id(control.Id + "Value"),
        };
        return Reset(row, control).Frame(width: _settings.RowWidth);
    }

    /// <inheritdoc />
    public UiView Dropdown<TValue>(DropdownControl<TValue> control)
    {
        var options = control.Choices.Select(choice => new PickerOption<TValue>(choice.Label, choice.Value)).ToArray();
        var picker = new Picker<TValue>(control.Label, control.Value, options, control.Change)
        {
            Style = PickerStyle.Menu,
            Disabled = control.Disabled,
        }.Id(control.Id);
        return Reset(Labelled(control.Label, picker), control).Frame(width: _settings.RowWidth);
    }

    /// <inheritdoc />
    public UiView Text(TextControl control)
    {
        var field = new TextField(control.Placeholder, control.Value, control.Change, control.Disabled).Id(control.Id);
        return Reset(Labelled(control.Label, field.Frame(maxWidth: UiExtensions.Infinity)), control)
            .Frame(width: _settings.RowWidth);
    }

    /// <inheritdoc />
    public UiView Tabs(IReadOnlyList<string> labels, int selected, Action<int> change, UiView page)
    {
        // Super's tab view always has a picked tab, so the matches of a shared search go in the first.
        selected = Math.Max(selected, 0);
        var tabs = new TabView(selected, change);
        for (var i = 0; i < labels.Count; i++)
        {
            // Only the picked tab is shown, so the others stay empty.
            tabs.Add(new Tab(labels[i], i == selected ? page : new VStack()));
        }

        return tabs.Frame(width: _settings.RowWidth + 24f, height: _settings.PageHeight);
    }

    /// <inheritdoc />
    public UiView Search(string query, string placeholder, Action<string> change) =>
        new TextField(placeholder, query, change).Id("Search").Frame(width: _settings.RowWidth);

    /// <inheritdoc />
    public UiView List(IReadOnlyList<UiView> rows)
    {
        var list = new VStack(HorizontalAlignment.Leading, _settings.Spacing);
        list.Add(rows);
        return new ScrollView { list.Padding(0f, 12f, 0f, 0f) }
            .Frame(maxWidth: UiExtensions.Infinity, maxHeight: UiExtensions.Infinity);
    }

    /// <inheritdoc />
    public UiView Page(UiView? search, UiView list)
    {
        if (search is null)
        {
            return list;
        }

        return new VStack(HorizontalAlignment.Leading, 8f)
        {
            search,
            list.Frame(maxHeight: UiExtensions.Infinity),
        };
    }

    /// <inheritdoc />
    public UiView Empty() => new VStack();

    /// <inheritdoc />
    public UiView Overlay(UiView frame, UiView prompt) => new ZStack { frame, prompt };

    /// <inheritdoc />
    public UiView Frame(FrameControl control)
    {
        var buttons = new HStack(VerticalAlignment.Center, _settings.Spacing);
        buttons.Add(new Spacer());
        foreach (var button in control.Buttons)
        {
            buttons.Add(new Button(button.Label, button.Click, !button.Enabled) { Style = ButtonStyle.Secondary }
                .Id(button.Id));
        }

        return new VStack(HorizontalAlignment.Leading, _settings.Spacing * 2f) { control.Content, buttons }
            .Padding(16f);
    }

    /// <inheritdoc />
    public UiView Confirm(ConfirmControl control)
    {
        var card = new Card
        {
            new Text($"{control.Message} ({control.SecondsLeft})").Id("ConfirmMessage"),
            new HStack(VerticalAlignment.Center, _settings.Spacing)
            {
                new Button(control.KeepLabel, control.Keep).Id("ConfirmKeep"),
                new Button(control.RevertLabel, control.Revert) { Style = ButtonStyle.Secondary }.Id("ConfirmRevert"),
            },
        };
        return card.Frame(maxWidth: UiExtensions.Infinity, maxHeight: UiExtensions.Infinity, alignment: Alignment.Center);
    }

    private UiView Labelled(string label, UiView control) =>
        new HStack(VerticalAlignment.Center, _settings.Spacing)
        {
            new Text(label).LineLimit(1).Frame(width: _settings.LabelWidth, alignment: Alignment.Leading),
            control,
        };

    // Right click sets a row back to its default, on a Super that has OnRightClick.
    private static UiView Reset(UiView view, IRowControl control) =>
#if SUPER_RIGHT_CLICK
        control.Disabled ? view : view.OnRightClick(control.Reset);
#else
        view;
#endif
}
