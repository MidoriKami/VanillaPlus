using System;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Simplified;
using Lumina.Text.ReadOnly;

namespace VanillaPlus.Native.Nodes;

public class TextInputWithHintNode : ResNode {
    private readonly TextInputNode textInputNode;
    private readonly SimpleImageNode helpNode;

    public unsafe AtkResNode* FocusNode => textInputNode.FocusNode;

    public TextInputWithHintNode() {
        textInputNode = new TextInputNode {
            PlaceholderString = Strings.Common_SearchPlaceholder,
        };
        textInputNode.AttachNode(this);

        helpNode = new SimpleImageNode {
            TexturePath = "ui/uld/CircleButtons.tex",
            TextureCoordinates = new Vector2(112.0f, 84.0f),
            TextureSize = new Vector2(28.0f, 28.0f),
            TextTooltip = Strings.Tooltip_SearchRegexSupport,
        };
        helpNode.AttachNode(this);
    }

    public required Action<ReadOnlySeString>? OnInputReceived {
        get => textInputNode.OnInputReceived;
        set => textInputNode.OnInputReceived = value;
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        helpNode.Size = new Vector2(Height, Height);
        helpNode.Position = new Vector2(Width - helpNode.Width - 5.0f, 0.0f);

        textInputNode.Size = new Vector2(Width - helpNode.Width - 5.0f, Height);
        textInputNode.Position = new Vector2(0.0f, 0.0f);
    }

    public ReadOnlySeString SearchString {
        get => textInputNode.String;
        set => textInputNode.String = value;
    }
}
