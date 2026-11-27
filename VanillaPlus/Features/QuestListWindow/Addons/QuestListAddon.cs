using System;
using System.Linq;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Primitives.NativeAddon;
using Lumina.Text.ReadOnly;
using VanillaPlus.Features.QuestListWindow.Nodes;
using KamiToolKit.UI.Nodes.ComponentNode;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Features.QuestListWindow.Addons;

public class QuestListAddon : NativeAddon {

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        base.OnSetup(addon, atkValueSpan);

        new VerticalListNode {
            Position = ContentStartPosition,
            Size = ContentSize,
            StretchWidth = true,
            ItemSpacing = 4.0f,
            InitialNodes = [
                new SearchInputNode {
                    Height = 26.0f,
                    OnInputReceived = OnSearchUpdated,
                },
                listNode = new ListNode<MarkerInfo, QuestListItemNode> {
                    Height = ContentSize.Y - 26.0f - 4.0f,
                    AutoResetScroll = false,
                    ItemSpacing = 3.0f,
                    Options = [],
                },
            ],
        }.AttachNode(this);
    }

    protected override unsafe void OnUpdate(AtkUnitBase* addon) {
        base.OnUpdate(addon);

        listNode?.Options = [
            .. Map.Instance()->UnacceptedQuestMarkers
                .Where(item => lastSearchString == string.Empty || MarkerInfoExtensions.IsRegexMatch(item, lastSearchString))
                .OrderBy(item => item.Distance),
        ];

        listNode?.Update();
    }

    protected override unsafe void OnFinalize(AtkUnitBase* addon) {
        base.OnFinalize(addon);

        listNode = null;
    }

    private void OnSearchUpdated(ReadOnlySeString searchString) {
        lastSearchString = searchString.ToString();
        listNode?.ResetScroll();
    }

    private ListNode<MarkerInfo, QuestListItemNode>? listNode;
    private string lastSearchString = string.Empty;
}
