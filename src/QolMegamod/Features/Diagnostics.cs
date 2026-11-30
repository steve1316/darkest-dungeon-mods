using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DDX.Managed;

namespace QolMegamod.Features;

/// <summary>Logs the game events that later tweaks depend on: heal and stress sources, loot, act-outs, camps and quest rewards.</summary>
/// <remarks>Only active when Log level is Debug. It changes nothing in the game.</remarks>
public sealed unsafe class Diagnostics : IFeature
{
    /// <summary>The one instance, for the static unmanaged quest-reward wrapper.</summary>
    private static Diagnostics? _instance;

    /// <summary>The next function in the `GenerateQuestRewards` chain.</summary>
    private static GameHookNext _nextQuestRewards;

    /// <summary>The client, for logging and game-object access.</summary>
    private QolClient _client = null!;

    /// <summary>Hooks every point the spike watches and wraps quest-reward generation.</summary>
    /// <param name="client">The client, which owns hook registration and logging.</param>
    public void Register(QolClient client)
    {
        _client = client;
        _instance = this;
        client.Hook(this, "hp_heal", HookPhase.After);
        client.Hook(this, "stress_heal", HookPhase.After);
        client.Hook(this, "loot_generated", HookPhase.After);
        client.Hook(this, "act_out", HookPhase.Before);
        client.Hook(this, "camp_start", HookPhase.After);
        client.Hook(this, "camp_end", HookPhase.After);
        client.Wrap("Quest::System::GenerateQuestRewards", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&GenerateQuestRewards, out _nextQuestRewards);
    }

    /// <summary>Does nothing. Logging follows the client's log level, so there is no state to apply.</summary>
    /// <param name="settings">The campaign's current settings.</param>
    public void Apply(Settings settings) { }

    /// <summary>Does nothing. Outside a campaign the client's log level is back to its default, which hides Debug lines.</summary>
    public void Reset() { }

    /// <summary>Writes one line per hook event while the log level is Debug.</summary>
    /// <param name="point">The hook point name.</param>
    /// <param name="context">The borrowed hook context, valid only during this call.</param>
    public void OnHook(string point, HookContext* context)
    {
        if (!_client.IsEnabled(LogLevel.Debug))
            return;
        string line = $"diag {point} {context->Phase}: actor={ActorName(context->Actor)} source={Text(context->Source)} type={Text(context->Type)} kind={context->Kind}";
        line += point switch
        {
            "hp_heal" or "stress_heal" => $" amount={context->Amount:0.###} result={context->Result:0.###} synthetic={context->Synthetic}",
            "loot_generated" => $" window=[{Items(_client.Ddx.Objects.Inventory(context->Inventory))}]",
            _ => "",
        };
        _client.Log(LogLevel.Debug, line);
    }

    /// <summary>Wraps `Quest::System::GenerateQuestRewards`. It calls the game first, then logs every generated quest's rewards.</summary>
    /// <param name="system">The game's quest system.</param>
    /// <param name="quests">The `std::vector` of generated quests.</param>
    /// <param name="generation">The quest generation rules.</param>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void GenerateQuestRewards(nint system, nint quests, nint generation)
    {
        ((delegate* unmanaged[Cdecl]<nint, nint, nint, void>)_nextQuestRewards.Address)(system, quests, generation);
        try
        {
            var self = _instance;
            if (self is null || !self._client.IsEnabled(LogLevel.Debug))
                return;
            int i = 0;
            foreach (var rewards in self._client.Ddx.Objects.QuestRewards(quests))
                self._client.Log(LogLevel.Debug, $"diag quest_rewards #{i++}: [{Items(rewards)}]");
            self._client.Log(LogLevel.Debug, $"diag quest_rewards: {i} quests");
        }
        catch (Exception error)
        {
            _instance?._client.Log(LogLevel.Debug, $"diag quest_rewards failed: {error.Message}");
        }
    }

    /// <summary>Lists an inventory's items as `type/id x amount`, skipping empty slots.</summary>
    /// <param name="inventory">The inventory to list.</param>
    /// <returns>The items, comma-separated.</returns>
    private static string Items(Inventory inventory) =>
        string.Join(", ", inventory.Where(item => item.Amount > 0).Select(item => $"{item.Type}/{item.Id} x{item.Amount}"));

    /// <summary>Reads a borrowed UTF-8 string from the hook context.</summary>
    /// <param name="text">The pointer, possibly null.</param>
    /// <returns>The text, or `-` for null.</returns>
    private static string Text(byte* text) => text == null ? "-" : Marshal.PtrToStringUTF8((nint)text) ?? "-";

    /// <summary>Gets an actor's display name.</summary>
    /// <param name="actor">The borrowed actor handle, possibly zero.</param>
    /// <returns>The name, or `-` when there is no actor.</returns>
    private string ActorName(nint actor) => actor == 0 ? "-" : _client.Ddx.Objects.Actor(actor)?.Name ?? "?";
}
