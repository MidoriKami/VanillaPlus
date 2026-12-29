using System.Numerics;
using System.Text.Json.Serialization;
using VanillaPlus.Classes;

namespace VanillaPlus.Features.PositionalHelper;

public class PositionalHelperConfig : GameModificationConfig<PositionalHelperConfig> {
    protected override string FileName => "PositionalHelper";

    public Vector2 Position = Vector2.Zero;
    public bool ShowLearned = true;
    public bool ShowHit = true;
    public bool ShowMiss = true;
    public bool ShowChatMessage = true;

    [JsonIgnore]
    public bool IsMoveable = false;
}
