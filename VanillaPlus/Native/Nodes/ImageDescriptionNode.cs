using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using VanillaPlus.Classes;
using VanillaPlus.Utilities;

namespace VanillaPlus.Native.Nodes;

internal sealed class ImageDescriptionNode : ResNode {
    private const float GalleryButtonSize = 48.0f;
    private const float GalleryButtonGap = 8.0f;
    private static readonly Vector2 ChevronTextureSize = new(48.0f, 28.0f);

    private readonly CancellationTokenSource cancellationSource;
    private readonly CancellationToken cancellationToken;
    private readonly ResNode imageContainerNode;
    private readonly ImGuiImageNode imageNode;
    private readonly BorderNineGridNode frameNode;
    private readonly TextNode description;
    private readonly TextureButtonNode previousImageButton;
    private readonly TextureButtonNode nextImageButton;
    private IReadOnlyList<string> imagePaths = [];
    private int selectedImageIndex;
    private long imageLoadVersion;
    private bool hasLoadedImage;
    private Vector2 textureSize;

    public ImageDescriptionNode(LoadedModification modification) {
        cancellationSource = new CancellationTokenSource();
        cancellationToken = cancellationSource.Token;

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

        previousImageButton = CreateGalleryButton(90.0f, () => ChangeSelectedImage(-1));
        previousImageButton.AttachNode(imageContainerNode);

        nextImageButton = CreateGalleryButton(-90.0f, () => ChangeSelectedImage(1));
        nextImageButton.AttachNode(imageContainerNode);

        description.String = modification.Modification.ModificationInfo.Description;

        _ = DiscoverImagesAsync(modification.ClassName);
    }

    protected override void Dispose(bool isNativeDestructor) {
        if (IsDisposed) return;

        cancellationSource.Cancel();
        cancellationSource.Dispose();

        base.Dispose(isNativeDestructor);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        UpdateLayout();
    }

    private void UpdateLayout() {
        if (!hasLoadedImage) {
            imageContainerNode.IsVisible = false;
            previousImageButton.IsVisible = false;
            nextImageButton.IsVisible = false;
            description.Size = new Vector2(Math.Max(0.0f, Width - 64.0f), Math.Max(0.0f, Height - 32.0f));
            description.Position = new Vector2(32.0f, 16.0f);
            return;
        }

        var sectionHeight = Height * 2.0f / 3.0f;
        var imageAreaSize = new Vector2(Math.Max(0.0f, Width - 32.0f), Math.Max(0.0f, sectionHeight - 32.0f));

        imageContainerNode.Size = imageAreaSize;
        imageContainerNode.Position = new Vector2(16.0f, 16.0f);

        var showGalleryButtons = imagePaths.Count > 1;
        previousImageButton.IsVisible = showGalleryButtons;
        nextImageButton.IsVisible = showGalleryButtons;

        var galleryGutter = showGalleryButtons ? GalleryButtonSize + GalleryButtonGap : 0.0f;
        var imageViewportPosition = new Vector2(galleryGutter, 0.0f);
        var imageViewportSize = new Vector2(Math.Max(0.0f, imageAreaSize.X - 2.0f * galleryGutter), imageAreaSize.Y);
        var imageSize = imageViewportSize;
        if (textureSize is { X: > 0.0f, Y: > 0.0f } && imageViewportSize is { X: > 0.0f, Y: > 0.0f }) {
            var scale = Math.Min(imageViewportSize.X / textureSize.X, imageViewportSize.Y / textureSize.Y);

            imageSize = textureSize * scale;

            imageNode.Size = textureSize;
            imageNode.Scale = new Vector2(scale);

            imageNode.Position = imageViewportPosition + (imageViewportSize - imageSize) / 2.0f;
        }
        else {
            imageNode.Size = imageViewportSize;
            imageNode.Scale = Vector2.One;

            imageNode.Position = imageViewportPosition;
        }

        frameNode.Size = imageSize + new Vector2(32.0f, 32.0f);
        frameNode.Position = imageNode.Position - new Vector2(16.0f, 16.0f);

        if (showGalleryButtons) {
            previousImageButton.Size = new Vector2(GalleryButtonSize);
            previousImageButton.Position = new Vector2(0.0f, (imageAreaSize.Y - GalleryButtonSize) / 2.0f);
            nextImageButton.Size = new Vector2(GalleryButtonSize);
            nextImageButton.Position = new Vector2(imageAreaSize.X - GalleryButtonSize, (imageAreaSize.Y - GalleryButtonSize) / 2.0f);

            CenterChevron(previousImageButton, 90.0f);
            CenterChevron(nextImageButton, -90.0f);
        }

        description.Size = new Vector2(Math.Max(0.0f, Width - 64.0f), Math.Max(0.0f, Height - sectionHeight - 16.0f));
        description.Position = new Vector2(32.0f, sectionHeight + 16.0f);
    }

    private static TextureButtonNode CreateGalleryButton(float rotationDegrees, Action onClick) {
        var button = new TextureButtonNode {
            Size = new Vector2(GalleryButtonSize),
            TexturePath = "ui/uld/ActionBar_hr1.tex",
            TextureCoordinates = Vector2.Zero,
            TextureSize = ChevronTextureSize,
            IsVisible = false,
            OnClick = onClick,
        };
        button.ImageNode.RotationDegrees = rotationDegrees;
        return button;
    }

    private static void CenterChevron(TextureButtonNode button, float rotationDegrees) {
        button.ImageNode.Size = ChevronTextureSize;
        button.ImageNode.Position = (button.Size - ChevronTextureSize) / 2.0f;
        button.ImageNode.Origin = button.ImageNode.Size / 2.0f;
        button.ImageNode.RotationDegrees = rotationDegrees;
    }

    private async Task DiscoverImagesAsync(string className) {
        try {
            var discoveredPaths = await RemoteImageAssetManager.GetGalleryImagePathsAsync(
                className,
                cancellationToken
            );

            await IFramework.Get().Run(() => {
                if (IsDisposed || cancellationToken.IsCancellationRequested) return;
                imagePaths = discoveredPaths;
                selectedImageIndex = 0;
                UpdateLayout();
            });

            if (IsDisposed || cancellationToken.IsCancellationRequested || discoveredPaths.Count == 0) return;

            var loadVersion = Interlocked.Increment(ref imageLoadVersion);
            for (var index = 0; index < discoveredPaths.Count; index++) {
                if (await LoadImageAsync(discoveredPaths[index], loadVersion, index)) return;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
        }
        catch (Exception exception) {
            IPluginLog.Get().Warning(exception, "Unable to discover remote modification images.");
        }
    }

    private void ChangeSelectedImage(int direction) {
        if (imagePaths.Count < 2 || IsDisposed) return;

        selectedImageIndex = (selectedImageIndex + direction + imagePaths.Count) % imagePaths.Count;
        UpdateLayout();

        var loadVersion = Interlocked.Increment(ref imageLoadVersion);
        _ = LoadImageAsync(imagePaths[selectedImageIndex], loadVersion);
    }

    private async Task<bool> LoadImageAsync(string imagePath, long loadVersion, int? imageIndex = null) {
        IDalamudTextureWrap? texture = null;
        try {
            var rentedTexture = await ITextureProvider.Get().GetFromFile(imagePath).RentAsync();
            texture = rentedTexture;
            if (cancellationToken.IsCancellationRequested || loadVersion != Volatile.Read(ref imageLoadVersion)) {
                rentedTexture.Dispose();
                return false;
            }

            var wasLoaded = false;
            await IFramework.Get().Run(() => {
                if (IsDisposed || cancellationToken.IsCancellationRequested || loadVersion != Volatile.Read(ref imageLoadVersion)) {
                    rentedTexture.Dispose();
                    return;
                }

                imageNode.LoadTexture(rentedTexture);
                textureSize = rentedTexture.Size;
                imageNode.TextureSize = textureSize;
                hasLoadedImage = true;
                if (imageIndex is { } index) selectedImageIndex = index;
                imageContainerNode.IsVisible = true;
                UpdateLayout();
                wasLoaded = true;
            });

            texture = null;
            return wasLoaded;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
            texture?.Dispose();
            return false;
        }
        catch (Exception exception) {
            texture?.Dispose();
            IPluginLog.Get().Warning(exception, $"Unable to load cached modification image {imagePath}.");

            if (!hasLoadedImage) {
                await IFramework.Get().Run(() => {
                    if (IsDisposed || loadVersion != Volatile.Read(ref imageLoadVersion)) return;
                    UpdateLayout();
                });
            }

            return false;
        }
    }
}
