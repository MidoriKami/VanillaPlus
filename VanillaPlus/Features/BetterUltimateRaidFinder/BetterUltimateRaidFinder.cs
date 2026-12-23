using System.Numerics;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Services.Controllers;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.BetterUltimateRaidFinder;

public class BetterUltimateRaidFinder : GameModification {
    private const short BaseVisibleRowsCount = 6;
    private const short AdjustedVisibleRowsCount = 8; // this is limited by AddonRaidFinder._entries array size

    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_BetterUltimateRaidFinder,
        Description = Strings.ModificationDescription_BetterUltimateRaidFinder,
        ImageName = "BetterUltimateRaidFinder.png",
        Type = ModificationType.UserInterface,
        Authors = ["anomek"],
        Tags = ["Duty Finder"],
    };

    private AddonController<AddonRaidFinder>? raidFinderController;

    private ushort additionalHeight;
    private bool initialized;           // guard for cases where plugin/mod is enabled when addon is visible
    private bool listExpanded;

    public override async Task OnEnableAsync() {
        unsafe {
            raidFinderController = new AddonController<AddonRaidFinder> {
                AddonName = "RaidFinder",
                OnPreSetup = PreSetupRaidFinder,
                OnPreRefresh = RefreshRaidFinder,
                OnFinalize = FinalizeRaidFinder,
            };
        }
        initialized = false;
        listExpanded = false;

        await raidFinderController.EnableAsync();
    }

    private unsafe void PreSetupRaidFinder(AddonRaidFinder* addon) {
        var listComponent = addon->AtkUnitBase.GetComponentById<AtkComponentList>(46);
        if (listComponent is null) return;

        // calling SetVisibleRowCount after Setup is not enough, new renderer nodes would never be initialized
        // below will create necessary amount of renderer nodes, and they will be later initialized in SetupRenderer during Setup
        // renderer nodes need one extra element over visibleRowsCount to handle scrolling
        listComponent->RebuildRendererNodes(AdjustedVisibleRowsCount + 1);
        initialized = true;
        listExpanded = false;
    }

    public override async Task OnDisableAsync() {
        await raidFinderController.DisposeAsyncSafe();
        raidFinderController = null;
    }

    private unsafe void RefreshRaidFinder(AddonRaidFinder* addon) {
        if (!initialized) return;
        if (addon->SelectedTab is 3) {
            TogglePartVisibility(addon, false);
            ResizeList(addon, true);
        }
        else {
            TogglePartVisibility(addon, true);
            ResizeList(addon, false);
        }
    }

    private unsafe void FinalizeRaidFinder(AddonRaidFinder* addon) {
        if (!initialized) return;
        if (addon->SelectedTab is 3) {
            TogglePartVisibility(addon, false);
            ResizeList(addon, true);
        }
        else {
            TogglePartVisibility(addon, true);
            ResizeList(addon, false);
        }
        initialized = false;
        listExpanded = false;
    }

    private unsafe void ResizeList(AddonRaidFinder* addon, bool shouldIncreaseSize) {
        var dutyDisclaimerNode = addon->AtkUnitBase.GetNodeById<AtkComponentNode>(60);
        if (dutyDisclaimerNode is null) return;

        var listComponent = addon->AtkUnitBase.GetComponentById<AtkComponentList>(46);
        if (listComponent is null) return;

        var listNode = listComponent->OwnerNode;

        if (shouldIncreaseSize) {
            if (listExpanded) return;
            listExpanded = true;
            var listBottom = listNode->AtkResNode.Bounds.Bottom;
            var disclaimerTop = dutyDisclaimerNode->AtkResNode.Bounds.Top;

            additionalHeight = (ushort) (disclaimerTop - listBottom - 8.0f);

            listComponent->SetSize(listNode->AtkResNode.Width, (ushort)(listNode->AtkResNode.Height + additionalHeight));
            listComponent->SetVisibleRowCount(AdjustedVisibleRowsCount);
        }
        else {
            if (!listExpanded) return;
            listExpanded = false;

            listComponent->SetSize(listNode->AtkResNode.Width, (ushort)(listNode->AtkResNode.Height - additionalHeight));
            listComponent->SetVisibleRowCount(BaseVisibleRowsCount);
        }
    }

    private static unsafe void TogglePartVisibility(AddonRaidFinder* addon, bool isVisible) {
        var nineGridNode = addon->AtkUnitBase.GetNodeById<AtkNineGridNode>(47);
        if (nineGridNode is not null) {
            nineGridNode->AtkResNode.Visible = isVisible;
        }

        var matchingRequirementsSectionNode = addon->AtkUnitBase.GetNodeById<AtkResNode>(48);
        if (matchingRequirementsSectionNode is not null) {
            matchingRequirementsSectionNode->Visible = isVisible;
        }

        var purposeSectionNode = addon->AtkUnitBase.GetNodeById<AtkResNode>(52);
        if (purposeSectionNode is not null) {
            purposeSectionNode->Visible = isVisible;
        }

        var practiceSectionNode = addon->AtkUnitBase.GetNodeById<AtkResNode>(56);
        if (practiceSectionNode is not null) {
            practiceSectionNode->Visible = isVisible;
        }
    }
}
