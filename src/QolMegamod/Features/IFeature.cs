namespace QolMegamod.Features;

/// <summary>One gameplay tweak. Each tweak is a class that implements this and is listed in `QolClient`.</summary>
public interface IFeature
{
    /// <summary>Registers the hooks this tweak needs. Called once from `OnInitialize`, before any campaign loads.</summary>
    /// <param name="client">The client, which owns hook registration and logging.</param>
    void Register(QolClient client);

    /// <summary>Applies the committed settings. Called after a campaign loads and after each Save in Mod Options.</summary>
    /// <param name="settings">The campaign's current settings.</param>
    void Apply(Settings settings);

    /// <summary>Restores vanilla behaviour and drops campaign state. Called when the campaign closes.</summary>
    void Reset();
}
