using System.Runtime.InteropServices;
using DDX.Managed;
using QolMegamod.Features;

namespace QolMegamod;

/// <summary>The QoL Megamod DDX client. It registers the Mod Options form and routes its events to each feature.</summary>
public sealed unsafe class QolClient : DDXClient
{
    /// <summary>Every tweak, in the order they register and apply.</summary>
    private readonly IFeature[] _features = [new Diagnostics()];

    /// <summary>The features registered for each (point, phase). A key exists only once DDX accepted it, so a shared pair is registered once.</summary>
    private readonly Dictionary<(string, HookPhase), List<IFeature>> _routes = [];

    /// <summary>True between a campaign's `loaded` event and its unload, so the unload runs once whichever path reports it first.</summary>
    private bool _campaignActive;

    /// <summary>The settings of the loaded campaign, or `Settings.Defaults` outside one.</summary>
    public Settings Current { get; private set; } = Settings.Defaults;

    /// <summary>The DDX API, for features that read game objects.</summary>
    public DDXApi Ddx => Api;

    /// <summary>Writes to `qol_megamod.log` beside the game's `app.log`.</summary>
    protected override string LogName => "qol_megamod";

    /// <summary>Registers a feature for a hook point. DDX then sends that point to the feature's `OnHook`.</summary>
    /// <param name="feature">The feature to route the point to.</param>
    /// <param name="point">The DDX hook point name, such as `hp_heal`.</param>
    /// <param name="phase">Before or after the game's own code.</param>
    /// <returns>False when DDX does not know the point or rejected the registration.</returns>
    public bool Hook(IFeature feature, string point, HookPhase phase)
    {
        if (!_routes.TryGetValue((point, phase), out var features))
        {
            if (!RegisterHook(point, phase))
            {
                Log(LogLevel.Info, $"hook {point} {phase}: registration failed");
                return false;
            }
            _routes[(point, phase)] = features = [];
        }
        if (!features.Contains(feature))
            features.Add(feature);
        return true;
    }

    /// <summary>Wraps a catalogued game function for a feature. See `vendor/ddx/docs/15-game-hooks.md` for the ids and signatures.</summary>
    /// <param name="id">The catalogue id, such as `Quest::System::GenerateQuestRewards`.</param>
    /// <param name="wrapper">An unmanaged function with the game function's exact signature.</param>
    /// <param name="next">The slot holding the next wrapper or the game function. Read it at call time.</param>
    /// <returns>False when the id is unknown or the game's bytes differ from what DDX expects.</returns>
    public bool Wrap(string id, nint wrapper, out GameHookNext next)
    {
        bool ok = WrapGameFunction(id, wrapper, out next);
        if (!ok)
            Log(LogLevel.Info, $"wrap {id}: failed");
        return ok;
    }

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

    /// <summary>Sends a hook event to every feature registered for its point and phase.</summary>
    /// <param name="context">The borrowed hook context, valid only during this call.</param>
    protected override void OnHook(HookContext* context)
    {
        string point = Marshal.PtrToStringUTF8((nint)context->Point) ?? "";
        if (_routes.TryGetValue((point, context->Phase), out var features))
            foreach (var feature in features)
                feature.OnHook(point, context);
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
