using System;
using System.Numerics;
using KamiToolKit.Core.Primitives.NodeBase;
using KamiToolKit.UI.Nodes.ComponentNode;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Classes;

public class FloatInputConfig : BaseConfigEntry {
    public required float InitialValue { get; set; }
    public required int Step { get; init; }
    public required Range Range { get; init; }

    public override NodeBase BuildNode() {
        var layoutNode = new HorizontalListNode {
            Height = 24.0f,
            ItemSpacing = 10.0f,
        };

        var numericInput = new NumericInputNode {
            Size = new Vector2(100.0f, 24.0f),
            Value = (int)InitialValue,
            Step = Step,
            Min = Range.Start.Value,
            Max = Range.End.Value,
            OnValueUpdate = newValue => {
                InitialValue = newValue;
                MemberInfo.SetValue(Config, newValue);
                Config.Save();
            },
        };

        layoutNode.AddNode(numericInput);
        layoutNode.AddNode(GetLabelNode());

        return layoutNode;
    }
}
