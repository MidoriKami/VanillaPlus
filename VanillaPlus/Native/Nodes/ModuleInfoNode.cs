using System;
using System.Diagnostics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces.Nodes;
using KamiToolKit.Core.Layout;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Native.Nodes;

public class ModuleInfoNode : ResNode, ILayoutFiller {

    public LayoutFill LayoutFill { get; set; } = LayoutFill.Both;

    private LoadedModification? modification;
    private LoadedState? displayedState;
    private LayoutNode? layoutContainer;
    private ITabbedContentNode? tabbedContentNode;
    private ModuleInformationNode? moduleInformationNode;

    private readonly Stopwatch informationViewTimer = new();
    private bool informationTabSelected = true;

    private readonly TextNode selectOptionNoticeNode;

    public ModuleInfoNode() {
        selectOptionNoticeNode = new TextNode {
            AlignmentType = AlignmentType.Center,
            LayoutFill = LayoutFill.Both,
            String = "Please select an option on the left.",
        };

        selectOptionNoticeNode.AttachNode(this);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        layoutContainer?.Size = Size;
        selectOptionNoticeNode.Size = Size;
    }

    protected override void Dispose(bool isNativeDestructor) {
        base.Dispose(isNativeDestructor);

        if (IsDisposed) return;
        modification?.Modification.UnloadConfigUi();
    }

    public void SetModification(LoadedModification? newModification) {
        if (modification == newModification) return;

        modification = newModification;
        RebuildModification();
    }

    private void RebuildModification() {
        displayedState = modification?.State;
        tabbedContentNode = null;
        moduleInformationNode = null;

        informationTabSelected = modification is not null;
        informationViewTimer.Reset();

        layoutContainer?.Dispose();

        selectOptionNoticeNode.IsVisible = modification is null;

        if (modification is null) return;

        informationViewTimer.Start();

        layoutContainer = NativeUiBuilder.Create(buildAction => buildAction
            .TextCentered(modification.Modification.ModificationInfo.DisplayName, 14)
            .Separator()
            .Spacer(1.0f)
            .TabbedContent(BuildTabs, configure: tabbedContent => {
                tabbedContentNode = tabbedContent;
                UpdateConfigurationTabState();
            })) as VerticalListNode;

        layoutContainer?.AttachNode(this);
        layoutContainer?.Size = Size;
    }

    public void RefreshModificationState() {
        if (modification is null || displayedState == modification.State) return;

        displayedState = modification.State;

        UpdateConfigurationTabState();
        moduleInformationNode?.UpdateModificationState(modification);
    }

    public void UpdateConfigUi()
        => modification?.Modification.UpdateConfigUi();

    public bool TryMarkModificationSeen() {
        if (modification is null) return false;
        if (!informationTabSelected) return false;
        if (informationViewTimer.Elapsed <= TimeSpan.FromSeconds(0.5f)) return false;

        return System.SystemConfig.ViewedModifications.Add(modification.ClassName);
    }

    private void BuildTabs(TabbedContentBuilder tabBar) {
        if (modification is null) return;

        // We will reflect to see if this game modification actually implements a custom BuildConfigUi,
        // if not then we won't make any tabs.
        var methodInfo = modification.Modification.GetType().GetMethod(nameof(GameModification.BuildConfigUi));
        var hasCustomConfigUi = methodInfo is { IsVirtual: true } && methodInfo.DeclaringType != typeof(GameModification);

        tabBar.AddTab("Information", BuildInformationTab, onTabChanged: OnInformationTabSelected);

        if (hasCustomConfigUi) {
            tabBar.AddTab("Configuration", builder => builder
                .BuildAction(modification.Modification.BuildConfigUi), onTabChanged: OnConfigurationTabSelected);
        }
    }

    private void OnInformationTabSelected() {
        informationTabSelected = true;
        informationViewTimer.Restart();
    }

    private void OnConfigurationTabSelected() {
        informationTabSelected = false;
        informationViewTimer.Reset();
    }

    private void BuildInformationTab(NodeBuilder nodeBuilder) {
        if (modification is null) return;

        moduleInformationNode = new ModuleInformationNode(modification);
        nodeBuilder.AddNode(moduleInformationNode);
    }

    private void UpdateConfigurationTabState() {
        if (modification?.State is LoadedState.Enabled) {
            tabbedContentNode?.EnableTab("Configuration");
        }
        else {
            tabbedContentNode?.DisableTab("Configuration");
            tabbedContentNode?.SelectTab("Information");
        }
    }
}
