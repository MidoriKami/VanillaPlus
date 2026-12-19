using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;
using Dalamud.Interface;
using VanillaPlus.Classes;

namespace VanillaPlus.Features.WindowBackground;

public class WindowBackgroundConfig : GameModificationConfig<WindowBackgroundConfig> {
    protected override string FileName => "WindowBackground";

    public override int Version => 1;

    public List<WindowBackgroundSetting> Settings = [
        new() { AddonName = "_ToDoList" },
    ];

    public WindowBackgroundSetting GetSettings(string addonName)
        => Settings.First(setting => setting.AddonName == addonName);

    protected override bool TryMigrateStep(ref int fileVersion, JsonObject fileData) {
        switch (fileVersion) {
            case 0:
                if (fileData["Settings"] is not JsonArray settingsArray) return false;

                foreach (var settingToken in settingsArray) {
                    if (settingToken is not JsonObject setting) continue;

                    if (setting["Padding"] is JsonObject oldPadding) {
                        var x = oldPadding["X"]?.GetValue<float>() ?? 15.0f;
                        var y = oldPadding["Y"]?.GetValue<float>() ?? 15.0f;

                        setting["PaddingVector"] = new JsonObject {
                            ["X"] = x,
                            ["Y"] = y,
                            ["Z"] = x,
                            ["W"] = y,
                        };

                        setting.Remove("Padding");
                    }
                }

                fileVersion = 1;
                return true;
        }

        return base.TryMigrateStep(ref fileVersion, fileData);
    }
}

public class WindowBackgroundSetting {
    public required string AddonName = string.Empty;
    public Vector4 Color = KnownColor.Black.Vector() with { W = 0.50f };
    public Vector4 PaddingVector = new(30.0f, 30.0f, 30.0f, 30.0f);
}
