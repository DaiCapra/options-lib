using System.Text.Json;
using System.Text.Json.Nodes;

namespace Artmann.Options;

/// <summary>Rewrites a stored options file before it is read into its class, for renamed or moved fields.</summary>
public static class OptionsMigration
{
    /// <summary>
    /// Reads the JSON file at <paramref name="path"/> and hands it to <paramref name="migrate"/>. When that returns
    /// true the changed JSON is written back, through a temp file. A missing or unreadable file is left alone. Call
    /// it before the first load of the file.
    /// </summary>
    /// <returns>Whether the file was rewritten.</returns>
    public static bool Run(string path, Func<JsonObject, bool> migrate)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        JsonObject? json;
        try
        {
            json = JsonNode.Parse(File.ReadAllText(path)) as JsonObject;
        }
        catch (JsonException)
        {
            return false;
        }

        if (json == null || !migrate(json))
        {
            return false;
        }

        string unfinished = path + ".tmp";
        try
        {
            File.WriteAllText(unfinished, json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            File.Move(unfinished, path, overwrite: true);
        }
        catch
        {
            File.Delete(unfinished);
            throw;
        }

        return true;
    }
}
