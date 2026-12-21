// The only Unity API used by MoonTrace. Never point at the player's real logs.
namespace UnityEngine;

internal static class Application
{
    public static string dataPath => Path.Combine(AppContext.BaseDirectory, "Assets");
    public static string persistentDataPath { get; set; } = string.Empty;
}
