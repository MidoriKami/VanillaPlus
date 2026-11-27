using System;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Primitives.NodeBase;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.ComponentNode;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Classes;

public class IntSliderConfig : BaseConfigEntry {
    public required Range Range { get; init; }
    public required int InitialValue { get; set; }

    public override NodeBase BuildNode() {
        var layoutNode = new HorizontalListNode {
            Height = 24.0f,
            ItemSpacing = 20.0f,
        };

        var sliderNode = new SliderNode {
            Size = new Vector2(175.0f, 24.0f),
            Range = Range,
            OnValueUpdate = OnOptionChanged,
            Value = InitialValue,
        };

        var labelNode = new CategoryTextNode {
            Size = new Vector2(0.0f, 24.0f),
            String = Label,
            AlignmentType = AlignmentType.TopLeft,
        };

        layoutNode.AddNode(sliderNode);
        layoutNode.AddNode(labelNode);

        return layoutNode;
    }

    private void OnOptionChanged(int newValue) {
        InitialValue = newValue;
        MemberInfo.SetValue(Config, newValue);
        Config.Save();
    }
}
