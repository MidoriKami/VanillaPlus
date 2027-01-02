using System.Numerics;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Simplified;

namespace VanillaPlus.Features.BetterTeleportWindow;

public unsafe class TeleportHeaderNode : SimpleComponentNode {

    private readonly CircleButtonNode ticketConfigButton;
    private readonly CounterNode gilCounter;
    private readonly CounterNode ticketCounter;

    public TeleportHeaderNode() {
        ticketConfigButton = new CircleButtonNode {
            Size = new Vector2(28.0f, 28.0f),
            Icon = CircleButtonIcon.GearCog,
            TextTooltip = IDataManager.Get().GetAddonText(8515), // "Open Teleport Settings"
            OnClick = () => AgentTeleport.Instance()->AgentInterface.SendCommand(2, [3, 0, 0]),
        };
        ticketConfigButton.AttachNode(this);

        gilCounter = new CounterNode {
            Size = new Vector2(100.0f, 24.0f),
            Position = new Vector2(200.0f, 12.0f),
            Scale = new Vector2(0.75f, 0.75f),
            TextAlignment = AlignmentType.Right,
            Font = CounterFont.Emj,
        };
        gilCounter.AttachNode(this);

        new IconImageNode {
            Size = new Vector2(24.0f, 24.0f),
            Position = new Vector2(gilCounter.Bounds.Right - 24.0f, 8.0f),
            IconId = 65002, // Gil
            TextTooltip = IDataManager.Get().GetAddonText(830), // Gil
        }.AttachNode(this);

        ticketCounter = new CounterNode {
            Size = new Vector2(50.0f, 24.0f),
            Position = new Vector2(375.0f, 12.0f),
            Scale = new Vector2(0.75f, 0.75f),
            Font = CounterFont.Emj,
        };
        ticketCounter.AttachNode(this);

        new IconImageNode {
            Size = new Vector2(24.0f, 24.0f),
            Position = new Vector2(ticketCounter.Bounds.Right - 8.0f, 8.0f),
            IconId = 25918, // Aetheryte Ticket.
            TextTooltip = IDataManager.Get().GetAddonText(9297),
        }.AttachNode(this);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        ticketConfigButton.Position = new Vector2(Width - 36.0f, 6.0f);
    }

    protected override void OnUpdate(AtkComponentBase* thisPtr, float delta) {
        base.OnUpdate(thisPtr, delta);

        gilCounter.Number = (int)InventoryManager.Instance()->GetGil();
        ticketCounter.Number = InventoryManager.Instance()->GetInventoryItemCount(7569);
    }
}