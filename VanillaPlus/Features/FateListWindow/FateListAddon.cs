using System;
using System.Linq;
using Dalamud.Game.ClientState.Fates;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Primitives.NativeAddon;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Features.FateListWindow;

public class FateListAddon : NativeAddon {
    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        base.OnSetup(addon, atkValueSpan);

        fateListNode = new ListNode<IFate, FateListItemNode> {
            Position = ContentStartPosition,
            Size = ContentSize,
            AutoResetScroll = false,
            ItemSpacing = 3.0f,
            Options = [],
        };
        fateListNode.AttachNode(this);
    }

    protected override unsafe void OnUpdate(AtkUnitBase* addon) {
        base.OnUpdate(addon);

        fateListNode?.Options = [
            .. IFateTable.Get()
                .Where(fate => fate is { State: FateState.Running or FateState.Preparing })
                .OrderBy(fate => fate.TimeRemaining),
        ];
    }

    private ListNode<IFate, FateListItemNode>? fateListNode;
}
