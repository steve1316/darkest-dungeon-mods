using System.Text.Json.Nodes;

namespace QolMegamod;

/// <summary>How much the client writes to its log.</summary>
public enum LogLevel
{
    /// <summary>Writes nothing.</summary>
    Off,

    /// <summary>Writes lifecycle events and applied settings.</summary>
    Info,

    /// <summary>Also writes raw option payloads and per-feature detail.</summary>
    Debug,
}

/// <summary>The committed Mod Options values for one campaign, with vanilla defaults for anything missing.</summary>
/// <param name="LogLevel">How much the client writes to its log.</param>
public sealed record Settings(LogLevel LogLevel)
{
    /// <summary>The values used before a campaign loads, after it closes, and for keys a save does not have yet.</summary>
    public static readonly Settings Defaults = new(LogLevel.Info);

    /// <summary>Reads settings from the Mod Options values object. Missing or unknown values fall back to `Defaults`.</summary>
    /// <param name="values">The committed values from a `loaded` or `changed` event.</param>
    /// <returns>The typed settings.</returns>
    public static Settings From(JsonObject values) => new(ParseLogLevel(values["log_level"]?.GetValue<string>()));

    /// <summary>Formats the settings as `key=value` pairs, using the same IDs as `options.json`.</summary>
    /// <returns>A single log-friendly line.</returns>
    public override string ToString() => $"log_level={LogLevel.ToString().ToLowerInvariant()}";

    /// <summary>Maps a `log_level` choice ID to its enum value.</summary>
    /// <param name="id">The choice ID, or null when the save lacks the key.</param>
    /// <returns>The matching level, or the default level for an unknown ID.</returns>
    private static LogLevel ParseLogLevel(string? id) =>
        id switch
        {
            "off" => LogLevel.Off,
            "info" => LogLevel.Info,
            "debug" => LogLevel.Debug,
            _ => Defaults.LogLevel,
        };
}
