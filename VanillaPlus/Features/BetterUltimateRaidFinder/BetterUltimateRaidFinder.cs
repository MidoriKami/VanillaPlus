using System.Numerics;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Client.UI;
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
        DisabledReason = "MidoriKami broke it, but is too busy to fix it at the moment. Will return soon.",
    };

    private AddonController<AddonRaidFinder>? raidFinderController;

    private ushort additionalHeight;

    public override async Task OnEnableAsync() {
        unsafe {
            raidFinderController = new AddonController<AddonRaidFinder> {
                AddonName = "RaidFinder",
                OnPreRefresh = RefreshRaidFinder,
                OnFinalize = FinalizeRaidFinder,
            };
        }

        await raidFinderController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await raidFinderController.DisposeAsyncSafe();
        raidFinderController = null;
    }

    // Note: This might backfire if there's a way to trigger multiple refreshes on the same tab...
    private unsafe void RefreshRaidFinder(AddonRaidFinder* addon) {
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
        if (addon->SelectedTab is 3) {
            TogglePartVisibility(addon, false);
            ResizeList(addon, true);
        }
        else {
            TogglePartVisibility(addon, true);
            ResizeList(addon, false);
        }
    }

    private unsafe void ResizeList(AddonRaidFinder* addon, bool shouldIncreaseSize) {
        var dutyDisclaimerNode = addon->AtkUnitBase.GetNodeById<AtkComponentNode>(60);
        if (dutyDisclaimerNode is null) return;

        var listComponent = addon->AtkUnitBase.GetComponentById<AtkComponentList>(46);
        if (listComponent is null) return;

        var listNode = listComponent->OwnerNode;

        if (shouldIncreaseSize) {
            var listBottom = listNode->AtkResNode.Bounds.Bottom;
            var disclaimerTop = dutyDisclaimerNode->AtkResNode.Bounds.Top;

            additionalHeight = (ushort) (disclaimerTop - listBottom - 8.0f);

            listNode->AtkResNode.Size += new Vector2(0.0f, additionalHeight);
        }
        else {
            listNode->AtkResNode.Size -= new Vector2(0.0f, additionalHeight);
        }

        addon->AtkUnitBase.RefreshSize();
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
