using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Layout;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;
using VanillaPlus.Classes;

namespace VanillaPlus.Native.Nodes;

public class ModuleInfoNode : ResNode, ILayoutFiller {

    public LayoutFill LayoutFill { get; set; } = LayoutFill.Both;

    private LoadedModification? modification;
    private LayoutNode? layoutContainer;
    private TextNode selectOptionNoticeNode;

    public ModuleInfoNode() {
        selectOptionNoticeNode = new TextNode {
            AlignmentType = AlignmentType.Center,
            LayoutFill = LayoutFill.Both,
            String = "Please select an option on the left.",
        };

        selectOptionNoticeNode.AttachNode(this);
    }

    public void SetModification(LoadedModification? newModification) {
        modification = newModification;

        layoutContainer?.Dispose();

        selectOptionNoticeNode.IsVisible = modification is null;

        if (modification is null) return;

        layoutContainer = NativeUiBuilder.Create(buildAction => buildAction
            .TextCentered(modification.Modification.ModificationInfo.DisplayName, 14)
            .Separator()
            .Spacer(1.0f)
            .TabbedContent(BuildTabs)) as VerticalListNode;

        layoutContainer?.AttachNode(this);
        layoutContainer?.Size = Size;
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        layoutContainer?.Size = Size;
        selectOptionNoticeNode.Size = Size;
    }

    private void BuildTabs(TabbedContentBuilder tabBar) {
        if (modification is null) return;

        // We will reflect to see if this game modification actually implements a custom BuildConfigUi,
        // if not then we won't make any tabs.
        var methodInfo = modification.Modification.GetType().GetMethod(nameof(GameModification.BuildConfigUi));
        var hasCustomConfigUi = methodInfo is { IsVirtual: true } && methodInfo.DeclaringType != typeof(GameModification);

        tabBar.AddTab("Information", BuildInformationTab);

        if (hasCustomConfigUi) {
            tabBar.AddTab("Configuration", builder => builder.BuildAction(modification.Modification.BuildConfigUi));
        }
    }

    private void BuildInformationTab(NodeBuilder nodeBuilder) {

    }
}
