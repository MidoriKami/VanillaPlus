using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using VanillaPlus.Classes;

namespace VanillaPlus.Features.GearsetRedirect;

public class GearsetRedirectConfig : GameModificationConfig<GearsetRedirectConfig> {
    protected override string FileName => "GearsetRedirect";
    public override int Version => 2;

    public List<GearsetRedirectionEntry> GearsetEntries = [];

    protected override bool TryMigrateConfig(int? fileVersion, JObject jObject) {
        switch (fileVersion) {
            case 1:
                GearsetEntries = jObject["Redirections"]?
                    .ToObject<Dictionary<int, List<RedirectionConfig>>>()?
                    .Select(ParseOldRedirectionEntry)
                    .ToList() ?? [];

                return true;
        }

        return false;
    }

    private static GearsetRedirectionEntry ParseOldRedirectionEntry(KeyValuePair<int, List<RedirectionConfig>> kvp) => new() {
        TargetGearsetId = kvp.Key,
        Redirections = kvp.Value,
    };
}

/// <summary>
/// Configuration definition for use with <see cref="GearsetRedirect"/>.
/// </summary>
public class GearsetRedirectionEntry {

    /// <summary>
    /// Gets or sets the gearset id used for this entry.
    /// </summary>
    public int TargetGearsetId { get; set; }

    /// <summary>
    /// Gets or sets the redirections used for this gearset entry.
    /// </summary>
    public List<RedirectionConfig> Redirections { get; set; } = [];
}

/// <summary>
/// Data object representing a singular specific redirection target.
/// Defines which gearset to switch to, if we are currently in <see cref="TerritoryType"/>.
/// </summary>
public class RedirectionConfig {
    public int AlternateGearsetId { get; set; }
    public uint TerritoryType { get; set; }
}
