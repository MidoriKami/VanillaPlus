using System;
using System.Linq;
using Dalamud.Game.Gui;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Primitives.NativeAddon;
using Lumina.Text.ReadOnly;
using VanillaPlus.Classes;
using VanillaPlus.Features.ListInventory.Nodes;
using VanillaPlus.Utilities;
using KamiToolKit.UI.Nodes.ComponentNode;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Features.ListInventory.Addons;

public class InventoryListAddon : NativeAddon {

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
                listNode = new ListNode<ItemStack, InventoryItemNode> {
                    Height = ContentSize.Y - 26.0f - 4.0f,
                    AutoResetScroll = false,
                    Options = [],
                },
            ],

        }.AttachNode(this);

        UpdateItemsList();

        IGameGui.Get().AgentUpdate += OnAgentUpdate;
    }

    protected override unsafe void OnFinalize(AtkUnitBase* addon) {
        base.OnFinalize(addon);

        IGameGui.Get().AgentUpdate -= OnAgentUpdate;

        listNode = null;
    }

    private void OnSearchUpdated(ReadOnlySeString searchString) {
        lastSearchString = searchString.ToString();

        UpdateItemsList();
        listNode?.ResetScroll();
    }

    private void OnAgentUpdate(AgentUpdateFlag updateFlags) {
        if (!updateFlags.HasFlag(AgentUpdateFlag.InventoryUpdate)) return;

        UpdateItemsList();
    }

    private void UpdateItemsList()
        => listNode?.Options = [
            .. Inventory.GetInventoryStacks()
                .Where(item => ItemStack.IsMatch(item, lastSearchString))
                .OrderBy(item => item.ItemName, StringComparer.OrdinalIgnoreCase),
        ];

    private ListNode<ItemStack, InventoryItemNode>? listNode;
    private string lastSearchString = string.Empty;

}
