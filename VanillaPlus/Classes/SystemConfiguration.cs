using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using VanillaPlus.Utilities;

namespace VanillaPlus.Classes;

public class SystemConfiguration : GameModificationConfig<SystemConfiguration> {
    protected override string FileName => "system";
    public override int Version => 2;

    public HashSet<string> EnabledModifications = [];
    public HashSet<string> ViewedModifications = [];
    public bool IsDebugMode = false;
    public string CurrentSearch = string.Empty;
    public DateTime LastSeasonalNotice = DateTime.MinValue;
    public bool PersistSearch = false;
    public bool SafeMode = false;

    protected override bool TryMigrateStep(ref int fileVersion, JsonObject fileData) {
        switch (fileVersion) {
            case 1:
                var viewedModifications = fileData[nameof(ViewedModifications)]?.Deserialize<HashSet<string>>() ?? [];
                var enabledModifications = fileData[nameof(EnabledModifications)]?.Deserialize<HashSet<string>>() ?? [];
                viewedModifications.UnionWith(enabledModifications);
                fileData[nameof(ViewedModifications)] = JsonSerializer.SerializeToNode(viewedModifications, FileHelpers.SerializerOptions);
                fileVersion = 2;
                return true;
        }

        return base.TryMigrateStep(ref fileVersion, fileData);
    }
}
