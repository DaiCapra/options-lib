using Super.Ui;

namespace Artmann.Options;

/// <summary>
/// How each kind of row is drawn, by the row's type. The window starts with the built-in kinds; a new kind is one
/// registration, and registering a built-in kind again replaces how it is drawn.
/// </summary>
public sealed class OptionRowDrawers<T>
    where T : class
{
    private readonly Dictionary<Type, Func<OptionRow<T>, RowContext<T>, UiView>> _drawers = [];

    /// <summary>Draws rows of this kind with this function.</summary>
    public void Draw<TRow>(Func<TRow, RowContext<T>, UiView> draw)
        where TRow : OptionRow<T>
    {
        _drawers[typeof(TRow)] = (row, context) => draw((TRow)row, context);
    }

    /// <summary>Whether rows of this type, or of a type it derives from, can be drawn.</summary>
    public bool CanDraw(Type rowType) => Find(rowType) is not null;

    /// <summary>Draws the row. It throws, naming the kind, when nothing draws it.</summary>
    public UiView Build(OptionRow<T> row, RowContext<T> context)
    {
        var draw = Find(row.GetType()) ?? throw Missing(row.GetType());
        return draw(row, context);
    }

    /// <summary>The error for a row kind nothing draws.</summary>
    public static InvalidOperationException Missing(Type rowType) =>
        new($"Nothing draws the option row kind {rowType.Name}. Register it with Draw<{rowType.Name}>(...) on the window.");

    private Func<OptionRow<T>, RowContext<T>, UiView>? Find(Type type)
    {
        for (var at = type; at is not null; at = at.BaseType)
        {
            if (_drawers.TryGetValue(at, out var draw))
            {
                return draw;
            }

            if (at.IsGenericType && _drawers.TryGetValue(at.GetGenericTypeDefinition(), out draw))
            {
                return draw;
            }
        }

        return null;
    }

    internal static OptionRowDrawers<T> WithBuiltIns()
    {
        var drawers = new OptionRowDrawers<T>();
        drawers.Draw<ToggleRow<T>>((row, c) => c.Controls.Toggle(new ToggleControl(
            row.Id,
            c.Label,
            c.Disabled,
            row.Get(c.Options),
            value =>
            {
                row.Set(c.Options, value);
                c.Changed();
            },
            c.Reset)));
        drawers.Draw<SliderRow<T>>((row, c) =>
        {
            var value = row.Get(c.Options);
            return c.Controls.Slider(new SliderControl(
                row.Id,
                c.Label,
                c.Disabled,
                row.Min,
                row.Max,
                row.Step,
                value,
                row.FormatValue(value),
                v =>
                {
                    row.Set(c.Options, v);
                    c.Changed();
                },
                c.Reset));
        });
        drawers.Draw<TextRow<T>>((row, c) => c.Controls.Text(new TextControl(
            row.Id,
            c.Label,
            c.Disabled,
            row.Placeholder,
            row.Get(c.Options),
            value =>
            {
                row.Set(c.Options, value);
                c.Changed();
            },
            c.Reset)));
        // A dropdown has a second type argument, so one drawer is registered for the open type.
        drawers._drawers[typeof(DropdownRow<,>)] = (row, c) => ((IDropdownRow<T>)row).Draw(c);
        drawers.Draw<CustomRow<T>>((row, c) => row.Build(c));
        return drawers;
    }
}
