using System.Text.Json;
using System.Text.Json.Nodes;

namespace Artmann.Options;

/// <summary>Keeps options in one JSON file, written through a temp file so a crash never leaves half a file.</summary>
public sealed class JsonOptionsFile<T> : IOptionsFile<T>
    where T : class, new()
{
    // Public fields count, so an options class can be plain fields.
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, IncludeFields = true };

    private readonly string _path;
    private readonly Func<JsonObject, bool>? _migrate;
    private readonly Action<Exception>? _loadFailed;
    private bool _migrated;

    /// <summary>
    /// Keeps the options at <paramref name="path"/>; the folder is made on the first save. <paramref name="migrate"/>,
    /// when given, runs once on the stored JSON before the first load; see <see cref="OptionsMigration.Run"/>.
    /// <paramref name="loadFailed"/> is told why when the file couldn't be read and the defaults were used instead.
    /// </summary>
    public JsonOptionsFile(string path, Func<JsonObject, bool>? migrate = null, Action<Exception>? loadFailed = null)
    {
        _path = path;
        _migrate = migrate;
        _loadFailed = loadFailed;
    }

    /// <inheritdoc />
    public T Load()
    {
        if (!_migrated && _migrate != null)
        {
            _migrated = true;
            OptionsMigration.Run(_path, _migrate);
        }

        if (!File.Exists(_path))
        {
            return new T();
        }

        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(_path), Json)
                ?? throw new JsonException($"{Path.GetFileName(_path)} holds no options.");
        }
        catch (JsonException e)
        {
            // Kept beside the file rather than overwritten by the next save, so the player's values can be recovered.
            File.Move(_path, _path + ".broken", overwrite: true);
            _loadFailed?.Invoke(e);
        }
        catch (IOException e)
        {
            _loadFailed?.Invoke(e);
        }

        return new T();
    }

    /// <inheritdoc />
    public void Save(T value)
    {
        string? folder = Path.GetDirectoryName(Path.GetFullPath(_path));
        if (folder != null)
        {
            Directory.CreateDirectory(folder);
        }

        string unfinished = _path + ".tmp";
        try
        {
            File.WriteAllText(unfinished, JsonSerializer.Serialize(value, Json));
            File.Move(unfinished, _path, overwrite: true);
        }
        catch
        {
            File.Delete(unfinished);
            throw;
        }
    }
}
