using DDX.Managed;
using QolMegamod.Features;

namespace QolMegamod;

/// <summary>The QoL Megamod DDX client. It registers the Mod Options form and routes its events to each feature.</summary>
public sealed unsafe class QolClient : DDXClient
{
    /// <summary>Every tweak, in the order they register and apply.</summary>
    private readonly IFeature[] _features = [];

    /// <summary>True between a campaign's `loaded` event and its unload, so the unload runs once whichever path reports it first.</summary>
    private bool _campaignActive;

    /// <summary>The settings of the loaded campaign, or `Settings.Defaults` outside one.</summary>
    public Settings Current { get; private set; } = Settings.Defaults;

    /// <summary>Writes to `qol_megamod.log` beside the game's `app.log`.</summary>
    protected override string LogName => "qol_megamod";

    /// <summary>Checks whether lines at a level are written. Use it to skip building costly debug text.</summary>
    /// <param name="level">The level to check. `LogLevel.Off` is never enabled.</param>
    /// <returns>True when the current log level includes `level`.</returns>
    public bool IsEnabled(LogLevel level) => level != LogLevel.Off && level <= Current.LogLevel;

    /// <summary>Writes a line to the client log when the current log level allows it.</summary>
    /// <param name="level">The level of this line. `LogLevel.Off` is never written.</param>
    /// <param name="message">The text to write.</param>
    public void Log(LogLevel level, string message)
    {
        if (IsEnabled(level))
            Api.Log(message);
    }

    /// <summary>Registers the Mod Options form and each feature's hooks.</summary>
    protected override void OnInitialize()
    {
        if (!RegisterModOptions())
            throw new InvalidOperationException("DDX mod options registration failed.");
        RegisterCampaignChanged();
        foreach (var feature in _features)
            feature.Register(this);
        Log(LogLevel.Info, $"initialized: options registered, {_features.Length} features");
    }

    /// <summary>Applies settings on `loaded` and `changed`, and resets every feature on `unloaded`.</summary>
    /// <param name="context">The Mod Options event and its values.</param>
    protected override void OnModOptions(ModOptionsContext context)
    {
        switch (context.Event)
        {
            case "loaded":
            case "changed":
                Current = Settings.From(context.Values);
                _campaignActive = true;
                Log(LogLevel.Info, $"{context.Event} {Current}");
                if (IsEnabled(LogLevel.Debug))
                    Api.Log($"{context.Event} raw values: {context.Values.ToJsonString()}");
                foreach (var feature in _features)
                    feature.Apply(Current);
                break;
            case "unloaded":
                Unload("unloaded");
                break;
            default:
                if (IsEnabled(LogLevel.Debug))
                    Api.Log($"{context.Event} draft: {context.Values.ToJsonString()}");
                break;
        }
    }

    /// <summary>Unloads when DDX reports the campaign closed. DDX on Windows never sends the Mod Options `unloaded` event.</summary>
    /// <remarks>DDX clears the campaign's active mods before resetting the menu, so the menu finds no active form to notify.</remarks>
    protected override void OnCampaignChanged()
    {
        if (!Api.ModsCampaign())
            Unload("unloaded (campaign closed)");
    }

    /// <summary>Resets every feature to vanilla and restores default settings. Does nothing outside a campaign.</summary>
    /// <param name="reason">The log line that says which path reported the unload.</param>
    private void Unload(string reason)
    {
        if (!_campaignActive)
            return;
        _campaignActive = false;
        Log(LogLevel.Info, reason);
        foreach (var feature in _features)
            feature.Reset();
        Current = Settings.Defaults;
    }
}
