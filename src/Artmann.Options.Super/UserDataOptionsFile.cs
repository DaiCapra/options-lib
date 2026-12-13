using System.Reflection;
using System.Text.Json.Nodes;
using Super;

namespace Artmann.Options.Super;

/// <summary>Keeps options in Super's <see cref="UserData"/>, one JSON file named after the class.</summary>
public sealed class UserDataOptionsFile<T> : IOptionsFile<T>
    where T : class, new()
{
    private readonly UserData _userData;
    private readonly Func<JsonObject, bool>? _migrate;
    private readonly JsonOptionsCopier<T> _copier = new();
    private bool _migrated;

    /// <summary>
    /// Uses <paramref name="userData"/>. <paramref name="migrate"/>, when given, runs once on the stored JSON before
    /// the first load; see <see cref="UserDataMigration.Run"/>.
    /// </summary>
    public UserDataOptionsFile(UserData userData, Func<JsonObject, bool>? migrate = null)
    {
        _userData = userData;
        _migrate = migrate;
    }

    /// <inheritdoc />
    public T Load()
    {
        Migrate();
        // UserData hands out one shared instance; a copy keeps the caller's changes out of it until Save.
        return _copier.Copy(_userData.Get<T>());
    }

    /// <inheritdoc />
    public void Save(T value)
    {
        Migrate();
        T shared = _userData.Get<T>();
        if (!ReferenceEquals(shared, value))
        {
            // UserData writes its shared instance, so the value's contents go onto it. Copying first keeps the
            // caller's lists and objects from being shared with it.
            T copy = _copier.Copy(value);
            foreach (FieldInfo field in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!field.IsInitOnly)
                {
                    field.SetValue(shared, field.GetValue(copy));
                }
            }

            foreach (PropertyInfo property in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.CanRead && property.CanWrite && property.GetIndexParameters().Length == 0)
                {
                    property.SetValue(shared, property.GetValue(copy));
                }
            }
        }

        _userData.Save<T>();
    }

    private void Migrate()
    {
        if (_migrated || _migrate == null)
        {
            return;
        }

        _migrated = true;
        UserDataMigration.Run(_userData, typeof(T), _migrate);
    }
}
