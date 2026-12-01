using System.Numerics;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI.Nodes;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Native.Nodes;

public class FeatureListItem : ListItemNode<LoadedModification>, IListItemNode {

    public static float ItemHeight => 48.0f;

    private readonly FeatureErrorStateNode errorStateNode;
    private readonly FeatureNormalStateNode normalStateNode;

    public FeatureListItem() {
        errorStateNode = new FeatureErrorStateNode {
            IsVisible = false,
        };
        errorStateNode.AttachNode(this);

        normalStateNode = new FeatureNormalStateNode {
            IsVisible = false,
        };
        normalStateNode.AttachNode(this);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        errorStateNode.Size = Size;
        errorStateNode.Position = new Vector2(0.0f, 0.0f);

        normalStateNode.Size = Size;
        normalStateNode.Position = new Vector2(0.0f, 0.0f);
    }

    protected override void SetNodeData(LoadedModification itemData) {
        var showErrorState = itemData.State is LoadedState.Errored or LoadedState.CompatError or LoadedState.ForceDisabled;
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
