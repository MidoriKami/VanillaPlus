using System.Drawing;
using System.Numerics;
using System.Text.Json.Serialization;
using Dalamud.Interface;
using FFXIVClientStructs.FFXIV.Component.GUI;
using VanillaPlus.Classes;

namespace VanillaPlus.Features.PositionalHelper;

public class PositionalHelperConfig : GameModificationConfig<PositionalHelperConfig> {
    protected override string FileName => "PositionalHelper";

    public bool ShowHit = true;
    public bool ShowMiss = true;
    public bool ShowChatMessage = true;

    public Vector2 Position = Vector2.Zero;
    public float Scale = 1.0f;
    public int FontSize = 24;
    public bool TextGlare = true;
    public FontType FontType = FontType.Axis;
    public Vector4 HitColor = KnownColor.ForestGreen.Vector();
    public Vector4 MissColor = KnownColor.OrangeRed.Vector();
    public Vector4 TextOutlineColor = KnownColor.Black.Vector();

    [JsonIgnore]
    public bool IsStyleDirty = true;

    [JsonIgnore]
    public bool IsMoveable = false;

    [JsonIgnore]
    public bool EnablePreview = false;
}
