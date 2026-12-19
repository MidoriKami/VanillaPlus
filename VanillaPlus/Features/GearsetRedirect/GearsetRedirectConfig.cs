using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using VanillaPlus.Classes;
using VanillaPlus.Utilities;

namespace VanillaPlus.Features.GearsetRedirect;

public class GearsetRedirectConfig : GameModificationConfig<GearsetRedirectConfig> {
    protected override string FileName => "GearsetRedirect";
    public override int Version => 2;

    public List<GearsetRedirectionEntry> GearsetEntries = [];

    protected override bool TryMigrateStep(ref int fileVersion, JsonObject fileData) {
        switch (fileVersion) {
            case 1:
                var oldRedirections = fileData["Redirections"] as JsonObject;
                var newEntries = new List<GearsetRedirectionEntry>();
                if (oldRedirections is not null) {
                    foreach (var (key, value) in oldRedirections) {
                        if (!int.TryParse(key, out var targetGearsetId)) continue;

                        var redirections = value?.Deserialize<List<RedirectionConfig>>(FileHelpers.SerializerOptions);
                        if (redirections is null) continue;

                        newEntries.Add(new GearsetRedirectionEntry {
                            TargetGearsetId = targetGearsetId,
                            Redirections = redirections,
                        });
                    }
                }

                fileData.Remove("Redirections");
                fileData[nameof(GearsetEntries)] = JsonSerializer.SerializeToNode(newEntries, FileHelpers.SerializerOptions);
                fileVersion = 2;
                return true;
        }

        return base.TryMigrateStep(ref fileVersion, fileData);
    }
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
