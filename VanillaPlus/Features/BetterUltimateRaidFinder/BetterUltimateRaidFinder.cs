using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Services.Controllers;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.BetterUltimateRaidFinder;

public class BetterUltimateRaidFinder : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_BetterUltimateRaidFinder,
        Description = Strings.ModificationDescription_BetterUltimateRaidFinder,
        ImageName = "BetterUltimateRaidFinder.png",
        Type = ModificationType.UserInterface,
        Authors = ["anomek"],
        Tags = ["Duty Finder"],
    };

    private AddonController? raidFinderController;
    private readonly uint[] hiddenNodeIds = [47, 48, 52, 56];

    private ushort originalListHeight; // todo: fix this sillyness.
    private ushort adjustedListHeight;
    private short originalVisibleRowCount;
    private short adjustedVisibleRowCount;
    private bool wasUltimateTab;

    public override async Task OnEnableAsync() {
        unsafe {
            raidFinderController = new AddonController {
                AddonName = "RaidFinder",
                OnSetup = SetupRaidFinder,
                OnRefresh= RefreshRaidFinder,
                OnFinalize = FinalizeRaidFinder,
            };
        }

        await raidFinderController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await raidFinderController.DisposeAsyncSafe();
        raidFinderController = null;
    }

    private unsafe void SetupRaidFinder(AtkUnitBase* addon) {
        var list = addon->GetComponentById<AtkComponentList>(46);
        var listNode = &list->OwnerNode->AtkResNode;
        var lastHiddenNode = addon->GetNodeById(56);

        originalListHeight = listNode->Height;
        adjustedListHeight = (ushort)(lastHiddenNode->Y + lastHiddenNode->Height - listNode->Y);

        originalVisibleRowCount = list->VisibleRowCount;
        adjustedVisibleRowCount = (short)(adjustedListHeight / list->ItemHeight); // just estimation, but should be good enough for a while

        wasUltimateTab = false;
        RefreshRaidFinder(addon);
    }

    private unsafe void RefreshRaidFinder(AtkUnitBase* addon) {
        var isUltimateTab = addon->GetComponentById<AtkComponentRadioButton>(44)->IsSelected;
        if (isUltimateTab == wasUltimateTab) return;

        if (isUltimateTab) {
            ApplyUltimateLayout(addon);
        }
        else {
            RestoreDefaultLayout(addon);
        }

        wasUltimateTab = isUltimateTab;
    }

    private unsafe void FinalizeRaidFinder(AtkUnitBase* addon) {
        if (wasUltimateTab) {
            RestoreDefaultLayout(addon);
        }
    }

    private unsafe void ApplyUltimateLayout(AtkUnitBase* addon) {
        foreach (var nodeId in hiddenNodeIds) {
            addon->GetNodeById(nodeId)->ToggleVisibility(false);
        }

        var list = addon->GetComponentById<AtkComponentList>(46);
        list->SetSize(list->OwnerNode->AtkResNode.Width, adjustedListHeight);
        list->SetVisibleRowCount(adjustedVisibleRowCount);
    }

    private unsafe void RestoreDefaultLayout(AtkUnitBase* addon) {
        foreach (var nodeId in hiddenNodeIds) {
            addon->GetNodeById(nodeId)->ToggleVisibility(true);
        }

        var list = addon->GetComponentById<AtkComponentList>(46);
        list->SetSize(list->OwnerNode->AtkResNode.Width, originalListHeight);
        list->SetVisibleRowCount(originalVisibleRowCount);
    }
}
