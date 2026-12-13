namespace Artmann.Options;

/// <summary>One entry of a list to pick from: the value and the text shown for it.</summary>
public sealed record Choice<T>(T Value, string Label);
