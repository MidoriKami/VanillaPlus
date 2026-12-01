using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Native.Nodes;

public class FeatureNormalStateNode : ResNode {

    private readonly CheckboxNode checkboxNode;
    private readonly TextNode titleTextNode;
    private readonly IconImageNode experimentalImageNode;
    private readonly TextNode authorTextNode;

    public FeatureNormalStateNode() {
        checkboxNode = new CheckboxNode();
        checkboxNode.AttachNode(this);

        experimentalImageNode = new IconImageNode {
            IconId = 60073,
            Alpha = 0.2f,
            IsVisible = false,
        };
        experimentalImageNode.AttachNode(this);

        titleTextNode = new TextNode {
            TextFlags = TextFlags.Ellipsis,
            AlignmentType = AlignmentType.BottomLeft,
        };
        titleTextNode.AttachNode(this);

        authorTextNode = new TextNode {
            FontType = FontType.Axis,
            TextFlags = TextFlags.Ellipsis,
            TextColor = ColorHelper.GetColor(3),
        };
        authorTextNode.AttachNode(this);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        checkboxNode.Size = new Vector2(Height * 2.0f / 3.0f, Height * 2.0f / 3.0f);
        checkboxNode.Position = new Vector2(Height / 6.0f, Height / 6.0f);

        titleTextNode.Size = new Vector2(Width - Height, Height / 2.0f);
        titleTextNode.Position = new Vector2(Height, 0.0f);

        authorTextNode.Size = new Vector2(Width - Height, Height / 2.0f);
        authorTextNode.Position = new Vector2(Height, Height / 2.0f);

        experimentalImageNode.Size = new Vector2(Height, Height);
        experimentalImageNode.Position = new Vector2(Width - Height, 0.0f);
    }

    public void SetNodeData(LoadedModification modification) {
        titleTextNode.String = modification.Modification.ModificationInfo.DisplayName;

        var authorList = string.Join(", ", modification.Modification.ModificationInfo.Authors);
        authorTextNode.String = Strings.Label_ModAuthorBy.Format(authorList);

        checkboxNode.SetValueSilent(modification.State is LoadedState.Enabled);

        experimentalImageNode.IsVisible = modification.Modification.IsExperimental;

        checkboxNode.OnChecked = _ => Task.Run(async () => {
            await ModificationManager.TryToggleModification(modification);
            await IFramework.Get().Run(() => SetNodeData(modification));
        });
    }
}
