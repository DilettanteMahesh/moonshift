// The only Unity API used by MoonTrace. Never point at the player's real logs.
namespace UnityEngine;

internal static class Application
{
    public static string dataPath => Path.Combine(AppContext.BaseDirectory, "Assets");
    public static string persistentDataPath { get; set; } = string.Empty;
}

// Standalone adapters for the Unity serialization calls used by the services.
public class MonoBehaviour { }

internal static class JsonUtility
{
    static readonly System.Text.Json.JsonSerializerOptions Options = new() { IncludeFields = true };

    public static string ToJson(object value) => System.Text.Json.JsonSerializer.Serialize(value, Options);

    public static T FromJson<T>(string text)
    {
        try { return System.Text.Json.JsonSerializer.Deserialize<T>(text, Options); }
        catch (System.Text.Json.JsonException ex) { throw new ArgumentException("Invalid JSON", ex); }
    }

    public static void FromJsonOverwrite(string text, MoonConfig target)
    {
        var loaded = FromJson<MoonConfig>(text);
        foreach (var field in typeof(MoonConfig).GetFields())
            if (!field.IsStatic) field.SetValue(target, field.GetValue(loaded));
    }
}
