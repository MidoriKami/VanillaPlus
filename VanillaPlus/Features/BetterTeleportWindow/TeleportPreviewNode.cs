using System.Numerics;
using Dalamud.Game.ClientState.Aetherytes;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Simplified;

namespace VanillaPlus.Features.BetterTeleportWindow;

public unsafe class TeleportPreviewNode : SimpleComponentNode {

    private readonly ColorImageNode backgroundNode;
    private readonly SimpleImageNode previewImageNode;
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

        labelNode = new TextNineGridNode {
            Size = new Vector2(350.0f, 32.0f),
            IsVisible = false,
            AlignmentType = AlignmentType.Center,
            FontSize = 24,
        };
        labelNode.AttachNode(this);
    }

    public void SetPreviewImage(IAetheryteEntry? entry) {
        if (entry is null) {
            ClearPreviewImage();
            return;
        }

        backgroundNode.IsVisible = true;

        // This doesn't like having the old texture unloaded, or the path themed, so we will load it directly.
        previewImageNode.PartsList[0]->UldAsset->AtkTexture.LoadTexture(entry.MapTexturePath);
        previewImageNode.IsVisible = true;

        labelNode.String = entry.PlaceName;
        labelNode.IsVisible = true;
    }

    private void ClearPreviewImage() {
        backgroundNode.IsVisible = false;
        previewImageNode.IsVisible = false;
        labelNode.IsVisible = false;
    }
}
