using System.Text.Json.Nodes;
using Super;

namespace Artmann.Options.Super;

/// <summary>Migrates a file of Super's <see cref="UserData"/>, for a game whose options sit inside a bigger file class.</summary>
public static class UserDataMigration
{
    /// <summary>
    /// Runs <see cref="OptionsMigration.Run"/> on the file <paramref name="userData"/> keeps for
    /// <paramref name="fileType"/>. Call it before the first <c>UserData.Get</c> of the type.
    /// </summary>
    /// <returns>Whether the file was rewritten.</returns>
    public static bool Run(UserData userData, Type fileType, Func<JsonObject, bool> migrate) =>
        OptionsMigration.Run(PathOf(userData, fileType), migrate);

    internal static string PathOf(UserData userData, Type fileType) =>
        Path.Combine(userData.Folder, fileType.Name + ".json");
}
