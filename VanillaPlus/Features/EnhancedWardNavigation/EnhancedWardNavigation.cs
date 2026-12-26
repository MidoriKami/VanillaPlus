using System;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Services.Controllers;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using KamiToolKit.UI.Nodes.Components;

namespace VanillaPlus.Features.EnhancedWardNavigation;

public class EnhancedWardNavigation : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.EnhancedWardNavigation_DisplayName,
        Description = Strings.EnhancedWardNavigation_Description,
        ImageName = "EnhancedWardNavigation.png",
        Type = ModificationType.UserInterface,
        Authors = ["Zeffuro"],
    };

    private AddonController? housingAddonController;

    private TextButtonNode? previousWardButtonNode;
    private TextButtonNode? nextWardButtonNode;

    private int currentWard;

    public override async Task OnEnableAsync() {
        unsafe {
            housingAddonController = new AddonController {
                AddonName = "HousingSelectBlock",
                OnPostSetup = SetupHousingSelectBlock,
                OnPostRefresh = RefreshHousingSelectBlock,
                OnPostRequestedUpdate = RefreshHousingSelectBlock,
                OnFinalize = FinalizeHousingSelectBlock,
            };
        }

        await housingAddonController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await housingAddonController.DisposeAsyncSafe();
        housingAddonController = null;
    }

    private unsafe void SetupHousingSelectBlock(AtkUnitBase* addon) {
        var selectButton = addon->GetNodeById(34);
        if (selectButton is null) return;

        var buttonY = selectButton->Y - 30.0f;
        var buttonX = selectButton->X;

        currentWard = addon->AtkValuesSpan[1].Int;

        previousWardButtonNode = new TextButtonNode {
            Position = new Vector2(buttonX, buttonY),
            Size = new Vector2(56.0f, 28.0f),
            String = Strings.EnhancedWardNavigation_ButtonPrevious,
            OnClick = () => SetCurrentWard(),
            IsEnabled = false,
        };
        previousWardButtonNode.AttachNode(addon->RootNode);

        nextWardButtonNode = new TextButtonNode {
            Position = new Vector2(buttonX + 60.0f, buttonY),
            Size = new Vector2(56.0f, 28.0f),
            String = Strings.EnhancedWardNavigation_ButtonNext,
            OnClick = () => SetCurrentWard(true),
        };
        nextWardButtonNode.AttachNode(addon->RootNode);
    }

    private unsafe void FinalizeHousingSelectBlock(AtkUnitBase* addon) {
        previousWardButtonNode?.Dispose();
        previousWardButtonNode = null;

        nextWardButtonNode?.Dispose();
        nextWardButtonNode = null;
    }

    private unsafe void RefreshHousingSelectBlock(AtkUnitBase* addon) {
        if (addon->AtkValuesSpan.Length < 2) return;

        IPluginLog.Get().Debug($"{addon->AtkValuesSpan[1].Int},  {addon->AtkValuesSpan[0].UInt}");

        currentWard = addon->AtkValuesSpan[1].Int;

        // 6 indicates that it's awaiting results from network, lock until this is cleared.
        ToggleButtons(addon->AtkValuesSpan[0].UInt is not 6);
    }

    private unsafe void SetCurrentWard(bool isNext = false) {
        var destinationWard = Math.Clamp(currentWard + (isNext ? 1 : -1), 0, 29);
        ToggleButtons(false);
        AgentHousingPortal.Instance()->AgentInterface.SendCommand(1, [1, destinationWard]);
    }

    private void ToggleButtons(bool enabled) {
        previousWardButtonNode?.IsEnabled = enabled && currentWard > 0;
        nextWardButtonNode?.IsEnabled = enabled && currentWard < 29;
    }
}
