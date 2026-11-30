using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DDX.Managed;

namespace QolMegamod;

/// <summary>Exports the entry point that DDX's native client loader calls.</summary>
public static unsafe class EntryPoint
{
    /// <summary>Registers the QoL Megamod client with the DDX host.</summary>
    /// <param name="info">Host details from DDX, including its API version and this mod's engine folder.</param>
    /// <returns>Zero on success, nonzero when the host is incompatible or initialization failed.</returns>
    [UnmanagedCallersOnly(EntryPoint = "engine_client_init", CallConvs = [typeof(CallConvCdecl)])]
    public static int Initialize(EngineClientInfo* info) => DDXClient.InitializeClient(new QolClient(), info);
}
