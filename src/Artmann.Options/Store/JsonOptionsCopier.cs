using System.Text.Json;

namespace Artmann.Options;

/// <summary>Copies and compares option sets through JSON, so a class needs no copy code of its own.</summary>
public sealed class JsonOptionsCopier<T> : IOptionsCopier<T>
    where T : class
{
    // The same shape Super's UserData writes: public fields count.
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false, IncludeFields = true };

    /// <inheritdoc />
    public T Copy(T value)
    {
        return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, Json), Json)
            ?? throw new InvalidOperationException($"{typeof(T).Name} couldn't be copied.");
    }

    /// <inheritdoc />
    public bool Same(T a, T b)
    {
        return JsonSerializer.Serialize(a, Json) == JsonSerializer.Serialize(b, Json);
    }
}
