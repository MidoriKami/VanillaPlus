using System;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Layout;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using VanillaPlus.Utilities;

namespace VanillaPlus.Native.Nodes;

internal sealed class ModuleInformationNode : ResNode, ILayoutFiller {

    public LayoutFill LayoutFill { get; set; } = LayoutFill.Vertical;

    private ModuleWarningNode? errorNode;
    private readonly ModuleWarningNode? warningNode;

    private readonly NodeBase detailNode;

    public ModuleInformationNode(LoadedModification loadedModification) {
        var gameModification = loadedModification.Modification.ModificationInfo;

        if (loadedModification.State.IsTrouble) {
            var errorTitle = loadedModification.State.ErrorString;
            var errorMessage = loadedModification.ErrorMessage;

            errorNode = new ModuleWarningNode(errorTitle, errorMessage, 61502, loadedModification.State is LoadedState.CompatError);
            errorNode.AttachNode(this);
        }

        if (gameModification.IsExperimental) {
            warningNode = new ModuleWarningNode(Strings.ModuleInfo_ExperimentalLabel, Strings.Tooltip_ExperimentalFeature);
        }

        var imagePaths = Assets.GetModificationImagePaths(loadedModification.Modification.GetType());
        detailNode = imagePaths.Length > 0
            ? new ImageDescriptionNode(loadedModification, imagePaths)
            : new TextNode {
                AlignmentType = AlignmentType.Center,
                TextFlags = TextFlags.WordWrap | TextFlags.MultiLine,
                FontSize = 14,
                LineSpacing = 22,
                FontType = FontType.Axis,
                String = gameModification.Description,
            };
        detailNode.AttachNode(this);

        warningNode?.AttachNode(this);
    }

    public void UpdateModificationState(LoadedModification loadedModification) {
        errorNode?.Dispose();
        errorNode = null;

        if (loadedModification.State.IsTrouble) {
            errorNode = new ModuleWarningNode(
                loadedModification.State.ErrorString,
                loadedModification.ErrorMessage,
                61502,
                loadedModification.State is LoadedState.CompatError
            );
            errorNode.AttachNode(this);
        }

        UpdateLayout();
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        UpdateLayout();
    }

    private void UpdateLayout() {
        var footerNodeCount = (errorNode is null ? 0 : 1) + (warningNode is null ? 0 : 1);
        var footerHeight = footerNodeCount is 0 ? 0.0f : 48.0f + 12.0f;

        var detailSize = new Vector2(Width, Math.Max(0.0f, Height - 8.0f - footerHeight - 8.0f));
        var detailPosition = new Vector2(0.0f, 8.0f);
        detailNode.Size = detailSize;
        detailNode.Position = detailPosition;

        var footerTop = detailPosition.Y + detailSize.Y + 12.0f;

        // If we need to show both at once
        if (errorNode is not null && warningNode is not null) {
            var footerWidth = (Width - 12.0f) / 2.0f;
            errorNode.SetLayoutWidth(footerWidth);
            errorNode.Position = new Vector2(0.0f, footerTop);

            warningNode.SetLayoutWidth(footerWidth);
            warningNode.Position = new Vector2(footerWidth + 12.0f, footerTop);
        }

        // Just Error
        else if (errorNode is not null) {
            errorNode.SetLayoutWidth(Width);
            errorNode.Position = new Vector2(0.0f, footerTop);
        }

        // Just warning
        else if (warningNode is not null) {
            warningNode.SetLayoutWidth(Width);
            warningNode.Position = new Vector2(0.0f, footerTop);
        }
    }
}
