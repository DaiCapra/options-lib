using Super.Ui;

namespace Artmann.Options.Super;

/// <summary>A row the game draws itself. It can edit the options through its context.</summary>
public sealed record CustomRow<T>(string Id, string LabelKey, Func<RowContext<T>, UiView> Build) : OptionRow<T>(Id, LabelKey)
    where T : class;
