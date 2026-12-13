using System.Text.Json;
using System.Text.Json.Nodes;
using Super;

namespace Artmann.Options;

/// <summary>Rewrites a stored options file before it is read into its class, for renamed or moved fields.</summary>
public static class OptionsMigration
{
    /// <summary>
    /// Reads the file <see cref="UserData"/> keeps for <paramref name="fileType"/> as JSON and hands it to
    /// <paramref name="migrate"/>. When that returns true the changed JSON is written back, through a temp file.
    /// A missing or unreadable file is left alone. Call it before the first <c>UserData.Get</c> of the type.
    /// </summary>
    /// <returns>Whether the file was rewritten.</returns>
    public static bool Run(UserData userData, Type fileType, Func<JsonObject, bool> migrate)
    {
        string path = Path.Combine(userData.Folder, fileType.Name + ".json");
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
