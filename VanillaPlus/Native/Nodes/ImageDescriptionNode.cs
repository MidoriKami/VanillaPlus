using System;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes;
using VanillaPlus.Classes;
using VanillaPlus.Utilities;

namespace VanillaPlus.Native.Nodes;

internal sealed class ImageDescriptionNode : ResNode {

    private readonly ResNode imageContainerNode;
    private readonly ImGuiImageNode imageNode;
    private readonly BorderNineGridNode frameNode;
    private readonly TextNode description;
    private Vector2 textureSize;

    public ImageDescriptionNode(LoadedModification modification) {
        description = new TextNode {
            AlignmentType = AlignmentType.TopLeft,
            TextFlags = TextFlags.WordWrap | TextFlags.MultiLine,
            FontSize = 14,
            LineSpacing = 22,
            FontType = FontType.Axis,
        };
        description.AttachNode(this);

        imageContainerNode = new ResNode {
            IsVisible = false,
        };
        imageContainerNode.AttachNode(this);

        imageNode = new ImGuiImageNode();
        imageNode.AttachNode(imageContainerNode);

        frameNode = new BorderNineGridNode {
            Offsets = new Vector4(40.0f),
        };
        frameNode.AttachNode(imageContainerNode);

        description.String = modification.Modification.ModificationInfo.Description;

        if (modification.Modification.ModificationInfo.ImageName is { } imageName) {
            Task.Run(async () => {
                var texture = await ITextureProvider.Get().GetFromFile(Assets.GetAssetPath(imageName)).RentAsync();
                await IFramework.Get().Run(() => {
                    if (IsDisposed) return;

                    imageNode.LoadTexture(texture);

                    textureSize = texture.Size;
                    imageNode.TextureSize = textureSize;

                    UpdateLayout();

                    imageContainerNode.IsVisible = true;
                });
            });
        }
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        UpdateLayout();
    }

    private void UpdateLayout() {
        var sectionHeight = Height * 2.0f / 3.0f;
        var imageAreaSize = new Vector2(Math.Max(0.0f, Width - 32.0f), Math.Max(0.0f, sectionHeight - 32.0f));

        imageContainerNode.Size = imageAreaSize;
        imageContainerNode.Position = new Vector2(16.0f, 16.0f);

        var imageSize = imageAreaSize;
        if (textureSize is { X: > 0.0f, Y: > 0.0f } && imageAreaSize is { X: > 0.0f, Y: > 0.0f }) {
            var scale = Math.Min(imageAreaSize.X / textureSize.X, imageAreaSize.Y / textureSize.Y);

            imageSize = textureSize * scale;

            imageNode.Size = textureSize;
            imageNode.Scale = new Vector2(scale);

            imageNode.Position = (imageContainerNode.Size - imageSize) / 2.0f;
        }
        else {
            imageNode.Size = imageContainerNode.Size;
            imageNode.Scale = Vector2.One;

            imageNode.Position = Vector2.Zero;
        }

        frameNode.Size = imageSize + new Vector2(32.0f, 32.0f);
        frameNode.Position = imageNode.Position - new Vector2(16.0f, 16.0f);

        description.Size = new Vector2(Math.Max(0.0f, Width - 64.0f), Math.Max(0.0f, Height - sectionHeight - 16.0f));
        description.Position = new Vector2(32.0f, sectionHeight + 16.0f);
    }
}
