using System.Numerics;
using Dalamud.Game.ClientState.Aetherytes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Simplified;
using Lumina.Excel.Sheets;
using Lumina.Extensions;

namespace VanillaPlus.Features.BetterTeleportWindow;

public class TeleportPreviewNode : SimpleComponentNode {

    private readonly ColorImageNode backgroundNode;
    private readonly SimpleImageNode previewImageNode;
    private readonly IconImageNode aetheryteIconNode;
    private readonly TextNineGridNode labelNode;

    public TeleportPreviewNode() {
        backgroundNode = new ColorImageNode {
            Size = new Vector2(350.0f, 350.0f),
            FitTexture = true,
            IsVisible = false,
            DisplayedColor = new Vector4(231.0f, 219.0f, 181.0f, 255.0f) / 255.0f,
        };
        backgroundNode.AttachNode(this);

        previewImageNode = new SimpleImageNode {
            Size = new Vector2(350.0f, 350.0f),
            TextureSize = new Vector2(2048.0f, 2048.0f),
            TextureCoordinates = Vector2.Zero,
            FitTexture = true,
            IsVisible = false,
        };
        previewImageNode.AttachNode(this);

        aetheryteIconNode = new IconImageNode {
            Size = new Vector2(32.0f, 32.0f),
            Origin = new Vector2(32.0f, 32.0f) / 2.0f,
            IconId = 60453,
            IsVisible = false,
        };
        aetheryteIconNode.AttachNode(this);

        labelNode = new TextNineGridNode {
            Size = new Vector2(350.0f, 32.0f),
            IsVisible = false,
            AlignmentType = AlignmentType.Center,
            FontSize = 24,
        };
        labelNode.AttachNode(this);
    }

    public unsafe void SetPreviewImage(IAetheryteEntry? entry) {
        if (entry is null) {
            ClearPreviewImage();
            return;
        }

        backgroundNode.IsVisible = true;

        // This doesn't like having the old texture unloaded, or the path themed, so we will load it directly.
        previewImageNode.PartsList[0]->UldAsset->AtkTexture.LoadTexture(entry.MapTexturePath);
        previewImageNode.IsVisible = true;

        aetheryteIconNode.IsVisible = false;
        if (entry.AetheryteData.ValueNullable?.Map.ValueNullable is { } map) {
            var marker = IDataManager.Get()
                .GetSubrowExcelSheet<MapMarker>()
                .GetRow(map.MapMarkerRange)
                .FirstOrNull(marker => marker.DataType == 3 && marker.DataKey.RowId == entry.AetheryteId);

            if (marker is not null) {
                var texturePosition = new Vector2(marker.Value.X, marker.Value.Y);
                aetheryteIconNode.Position = texturePosition / new Vector2(2048.0f, 2048.0f) * previewImageNode.Size - aetheryteIconNode.Size / 2.0f;
                aetheryteIconNode.IsVisible = true;
            }
        }

        labelNode.String = entry.PlaceName;
        labelNode.IsVisible = true;
    }

    private void ClearPreviewImage() {
        backgroundNode.IsVisible = false;
        previewImageNode.IsVisible = false;
        aetheryteIconNode.IsVisible = false;
        labelNode.IsVisible = false;
    }
}
