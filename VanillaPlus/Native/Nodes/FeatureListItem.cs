using System.Numerics;
using Dalamud.Game.Text.SeStringHandling;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;
using Lumina.Text.ReadOnly;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Native.Nodes;

public class FeatureListItem : ListItemNode<LoadedModification>, IListItemNode {

    public static float ItemHeight => 48.0f;

    public static ReadOnlySeString GetDisplayName(LoadedModification modification) {
        var displayName = modification.Modification.ModificationInfo.DisplayName;
        if (System.SystemConfig.ViewedModifications.Contains(modification.ClassName)) return displayName;

        return new SeStringBuilder()
            .AddText(displayName)
            .AddText(" ")
            .AddIcon((BitmapFontIcon)70)
            .Build()
            .EncodeWithNullTerminator();
    }

    private readonly FittedContentNode stateContentNode;

    private readonly FeatureErrorStateNode errorStateNode;
    private readonly FeatureNormalStateNode normalStateNode;

    public FeatureListItem() {

        // Wrap this in a LayoutNode so that nav is updated correctly.
        stateContentNode = new FittedContentNode();
        stateContentNode.AttachNode(this);

        errorStateNode = new FeatureErrorStateNode {
            IsVisible = false,
        };
        stateContentNode.AddNode(errorStateNode);

        normalStateNode = new FeatureNormalStateNode {
            IsVisible = false,
        };
        stateContentNode.AddNode(normalStateNode);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        stateContentNode.Size = Size;
        stateContentNode.Position = new Vector2(0.0f, 0.0f);
    }

    protected override void SetNodeData(LoadedModification itemData) {
        var showErrorState = itemData.State.IsTrouble;

        errorStateNode.IsVisible = showErrorState;
        normalStateNode.IsVisible = !showErrorState;

        if (showErrorState) {
            errorStateNode.SetNodeData(itemData);
        }
        else {
            normalStateNode.SetNodeData(itemData);
        }
    }
}
