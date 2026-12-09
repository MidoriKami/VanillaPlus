using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Native.Nodes;

// Todo: Remove this with NodeBuilder
public class LabelLayoutNode : LayoutNode {

    public bool FillWidth { get; set; }

    protected override IEnumerable<INavigationTarget> GetNavigationTargets(NavigationEdge edge)
        => NodeList.OfType<INavigationTarget>();

    protected override void OnUpdateSizes() {
        if (Nodes.Count is 0) return;

        var labelNode = Nodes[0];
        var labelNodeWidth = labelNode.Width;

        foreach (var node in Nodes.Skip(1)) {
            if (FillWidth) {
                node.Width = (Width - labelNodeWidth - FirstItemSpacing) / (Nodes.Count - 1);
            }
        }
    }

    protected override void OnUpdateLayout() {
        if (Nodes.Count is 0) return;

        var labelNode = Nodes[0];

        var labelNodeWidth = labelNode.Width;
        labelNode.Position = new Vector2(0.0f, 0.0f);

        var position = labelNodeWidth + FirstItemSpacing;
        foreach (var node in Nodes.Skip(1)) {
            node.X = position;

            position += node.Width + ItemSpacing;
        }
    }

    protected override void OnNavigationUpdate() {

    }
}
