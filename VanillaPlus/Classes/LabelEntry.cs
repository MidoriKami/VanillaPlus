using KamiToolKit.Core.Primitives.NodeBase;
using KamiToolKit.UI.Nodes;

namespace VanillaPlus.Classes;

public class LabelEntry : IConfigEntry {
    public string? Tooltip { get; set; }
    public required string Text { get; set; }

    public void Dispose() { }

    public NodeBase BuildNode() => new TextNode {
        String = Text,
    };
}
