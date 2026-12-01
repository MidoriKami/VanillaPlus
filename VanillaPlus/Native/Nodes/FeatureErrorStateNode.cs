using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Native.Nodes;

public class FeatureErrorStateNode : ResNode {

    private readonly IconImageNode errorImageNode;
    private readonly TextNode titleTextNode;
    private readonly TextNode errorTextNode;
    private readonly CircleButtonNode reloadButton;

    public FeatureErrorStateNode() {
        errorImageNode = new IconImageNode {
            IconId = 61502,
            FitTexture = true,
        };
        errorImageNode.AttachNode(this);

        titleTextNode = new TextNode {
            TextFlags = TextFlags.Ellipsis,
            AlignmentType = AlignmentType.BottomLeft,
        };
        titleTextNode.AttachNode(this);

        errorTextNode = new TextNode {
            FontType = FontType.Axis,
            TextFlags = TextFlags.Ellipsis,
            TextColor = ColorHelper.GetColor(3),
        };
        errorTextNode.AttachNode(this);

        reloadButton = new CircleButtonNode {
            Icon = CircleButtonIcon.Refresh,
            TextTooltip = Strings.Tooltip_RetryCompatibility,
        };
        reloadButton.AttachNode(this);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        errorImageNode.Size = new Vector2(Height * 2.0f / 3.0f, Height * 2.0f / 3.0f);
        errorImageNode.Position = new Vector2(Height / 6.0f, Height / 6.0f);

        UpdateTextLayout();

        reloadButton.Size = new Vector2(Height * 2.0f / 3.0f, Height * 2.0f / 3.0f);
        reloadButton.Position = new Vector2(Width - Height + Height / 6.0f, Height / 6.0f);
    }

    public void SetNodeData(LoadedModification modification) {
        titleTextNode.String = modification.Modification.ModificationInfo.DisplayName;

        var errorMessage = string.IsNullOrWhiteSpace(modification.ErrorMessage)
            ? Strings.Tooltip_ModificationFailedToLoad
            : modification.ErrorMessage;

        errorTextNode.String = modification.State switch {
            LoadedState.CompatError => "Compatability Error",
            LoadedState.Errored => "Load/Unload Error",
            LoadedState.ForceDisabled => "Developer Disabled",
            _ => modification.State.ToString(),
        };

        errorTextNode.TextTooltip = errorMessage;
        errorImageNode.TextTooltip = errorMessage;
        reloadButton.IsVisible = modification.State is LoadedState.CompatError;
        UpdateTextLayout();
    }

    // Resize the text nodes if the reload button is hidden.
    private void UpdateTextLayout() {
        var labelsWidth = Width - Height * (reloadButton.IsVisible ? 2.0f : 1.0f);

        titleTextNode.Size = new Vector2(labelsWidth, Height / 2.0f);
        titleTextNode.Position = new Vector2(Height, 0.0f);

        errorTextNode.Size = new Vector2(labelsWidth, Height / 2.0f);
        errorTextNode.Position = new Vector2(Height, Height / 2.0f);
    }
}
