using System.Linq;
using System.Numerics;
using KamiToolKit.Core.Primitives.ComponentNode;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Native.Nodes;

// Todo: Remove this with NodeBuilder
public class LabelLayoutNode : LayoutListNode {

    public bool FillWidth { get; set; }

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

    protected override void OnUpdateControllerNav() {
        var componentNodes = NodeList.OfType<ComponentNode>().ToList();
        if (componentNodes.Count is 0) return;

        foreach (var (index, node) in componentNodes.Index()) {
            node.NavIndex = index + NavIndex;
            node.NavUp = NavUp;
            node.NavDown = NavDown;

            // First Element
            if (index is 0) {
                node.NavLeft = componentNodes.Count - 1 + NavIndex;
            }
            else {
                node.NavLeft = index - 1 + NavIndex;
            }

            // Last Element
            if (index == componentNodes.Count - 1) {
                node.NavRight = NavIndex;
            }
            else {
                node.NavRight = index + 1 + NavIndex;
            }
        }
    }
}
