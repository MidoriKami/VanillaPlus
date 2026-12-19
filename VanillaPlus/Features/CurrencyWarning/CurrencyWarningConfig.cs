using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Dalamud.Interface;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using VanillaPlus.Utilities;

namespace VanillaPlus.Features.CurrencyWarning;

public class CurrencyWarningConfig : GameModificationConfig<CurrencyWarningConfig> {
    protected override string FileName => "CurrencyWarning";

    public bool HideInDuties = true;
    public Vector2 Position = Vector2.Zero;
    public float Scale = 1.0f;
    public uint LowIcon = 60073u;
    public uint HighIcon = 60074u;
    public Vector4 LowColor = KnownColor.Yellow.Vector();
    public Vector4 HighColor = KnownColor.OrangeRed.Vector();
    public bool PlayAnimations = true;

    public List<CurrencyWarningSetting> WarningSettings = [];

    [JsonIgnore] public bool IsMoveable = false;

    protected override bool TryMigrateStep(ref int fileVersion, JsonObject fileData) {
        switch (fileVersion) {
            case 0:
                var oldWarningSettings = fileData[nameof(WarningSettings)] as JsonArray;
                var warningSettings = oldWarningSettings?.Select(ParseOldWarningSetting).ToList() ?? [];
                fileData[nameof(WarningSettings)] = JsonSerializer.SerializeToNode(warningSettings, FileHelpers.SerializerOptions);
                fileVersion = 1;
                return true;
        }

        return base.TryMigrateStep(ref fileVersion, fileData);
    }

    private static CurrencyWarningSetting ParseOldWarningSetting(JsonNode? token) {
        var enableLowLimit = token?["EnableLowLimit"]?.GetValue<bool>() ?? false;
        var enableHighLimit = token?["EnableHighLimit"]?.GetValue<bool>() ?? false;
        var lowLimit = token?["LowLimit"]?.GetValue<int>() ?? 0;
        var highLimit = token?["HighLimit"]?.GetValue<int>() ?? 0;
        var itemId = token?["ItemId"]?.GetValue<uint>() ?? 0;

        return new CurrencyWarningSetting {
            ItemId = itemId,
            Mode = enableHighLimit ? WarningMode.Above : enableLowLimit ? WarningMode.Below : WarningMode.Above,
            Limit = enableHighLimit ? highLimit : enableLowLimit ? lowLimit : highLimit,
        };
    }
}

public class CurrencyWarningSetting {
    public uint ItemId;
    public WarningMode Mode = WarningMode.Above;
    public int Limit;
}
