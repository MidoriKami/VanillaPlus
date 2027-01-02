using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using VanillaPlus.Classes;

namespace VanillaPlus.Native.Nodes;

internal sealed class ImageDescriptionNode : ResNode {
    private readonly ResNode imageContainerNode;
    private readonly ImGuiImageNode imageNode;
    private readonly BorderNineGridNode frameNode;
    private readonly TextNode description;
    private readonly TextureButtonNode previousImageButton;
    private readonly TextureButtonNode nextImageButton;

    private readonly IReadOnlyList<string> imagePaths;
    private int selectedImageIndex;
    private int imageLoadVersion;

    public ImageDescriptionNode(LoadedModification modification, IReadOnlyList<string> imagePaths) {
        this.imagePaths = imagePaths;

        description = new TextNode {
            AlignmentType = AlignmentType.TopLeft,
            TextFlags = TextFlags.WordWrap | TextFlags.MultiLine,
            FontSize = 14,
            LineSpacing = 22,
            FontType = FontType.Axis,
        };
        description.AttachNode(this);

        imageContainerNode = new ResNode();
        imageContainerNode.AttachNode(this);

        imageNode = new ImGuiImageNode {
            IsVisible = false,
        };
        imageNode.AttachNode(imageContainerNode);

        frameNode = new BorderNineGridNode {
            Offsets = new Vector4(40.0f),
            IsVisible = false,
        };
        frameNode.AttachNode(imageContainerNode);

        previousImageButton = CreateGalleryButton(-90.0f, _ => ChangeSelectedImage(-1));
        previousImageButton.AttachNode(imageContainerNode);
        previousImageButton.IsVisible = imagePaths.Count > 1;

        nextImageButton = CreateGalleryButton(90.0f, _ => ChangeSelectedImage(1));
        nextImageButton.AttachNode(imageContainerNode);
        nextImageButton.IsVisible = imagePaths.Count > 1;

        description.String = modification.Modification.ModificationInfo.Description;

        if (imagePaths.Count > 0) {
            _ = LoadImageAsync(imagePaths[0], ++imageLoadVersion);
        }

        UpdateLayout();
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

        var viewportInset = previousImageButton.IsVisible ? previousImageButton.Size.X + 8.0f : 0.0f;
        var imageViewportPosition = new Vector2(viewportInset, 0.0f);
        var imageViewportSize = new Vector2(Math.Max(0.0f, imageAreaSize.X - viewportInset * 2.0f), imageAreaSize.Y);

        var buttonY = Math.Max(0.0f, (imageAreaSize.Y - previousImageButton.Size.Y) / 2.0f);
        previousImageButton.Position = new Vector2(0.0f, buttonY);
        nextImageButton.Position = new Vector2(Math.Max(0.0f, imageAreaSize.X - nextImageButton.Size.X), buttonY);

        var textureSize = imageNode.TextureSize;
        if (imageNode.IsVisible && textureSize is { X: > 0.0f, Y: > 0.0f } && imageViewportSize is { X: > 0.0f, Y: > 0.0f }) {
            var scale = Math.Min(imageViewportSize.X / textureSize.X, imageViewportSize.Y / textureSize.Y);

            var imageSize = textureSize * scale;

            imageNode.Size = textureSize;
            imageNode.Scale = new Vector2(scale);

            imageNode.Position = imageViewportPosition + (imageViewportSize - imageSize) / 2.0f;

            frameNode.Size = imageSize + new Vector2(32.0f, 32.0f);
            frameNode.Position = imageNode.Position - new Vector2(16.0f, 16.0f);
        }

        description.Size = new Vector2(Math.Max(0.0f, Width - 64.0f), Math.Max(0.0f, Height - sectionHeight - 16.0f));
        description.Position = new Vector2(32.0f, sectionHeight + 16.0f);
    }

    private static TextureButtonNode CreateGalleryButton(float rotationDegrees, Action<TextureButtonNode> onClick) {
        var imageSize = new Vector2(48.0f, 28.0f);
        var button = new TextureButtonNode {
            Size = new Vector2(48.0f),
            TexturePath = "ui/uld/ActionBar_hr1.tex",
            TextureCoordinates = Vector2.Zero,
            TextureSize = imageSize,
            OnClick = onClick,
        };

        button.RotationDegrees = rotationDegrees;
        button.Origin = button.Size / 2.0f;
        button.ImageNode.Size = imageSize;
        button.ImageNode.Position = (button.Size - imageSize) / 2.0f;

        return button;
    }

    private void ChangeSelectedImage(int direction) {
        if (imagePaths.Count < 2 || IsDisposed) return;

        selectedImageIndex = (selectedImageIndex + direction + imagePaths.Count) % imagePaths.Count;
        var loadVersion = ++imageLoadVersion;
        _ = LoadImageAsync(imagePaths[selectedImageIndex], loadVersion);
    }

    private async Task LoadImageAsync(string imagePath, int loadVersion) {
        try {
            var texture = await ITextureProvider.Get().GetFromFile(imagePath).RentAsync();
            await IFramework.Get().Run(() => {
                if (IsDisposed || loadVersion != imageLoadVersion) {
                    texture.Dispose();
                    return;
                }

                imageNode.LoadTexture(texture);
                imageNode.TextureSize = texture.Size;
                imageNode.IsVisible = true;
                frameNode.IsVisible = true;
                UpdateLayout();
            });
        }
        catch (Exception exception) {
            IPluginLog.Get().Warning(exception, "Unable to load modification preview image.");
        }
    }
}
