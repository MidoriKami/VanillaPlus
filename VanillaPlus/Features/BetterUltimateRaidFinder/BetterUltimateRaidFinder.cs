using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using Dalamud.Utility.Signatures;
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
    };

    private unsafe delegate void RebuildRendererNodesDelegate(AtkComponentList* thisPtr, short newNodeCount, uint categoryNodeId, uint rendererNodeId);

    [Signature("40 53 56 57 41 55 41 56 48 83 EC ?? 33 FF")]
    private RebuildRendererNodesDelegate? rebuildRendererNodes;

    private AddonController<AddonRaidFinder>? raidFinderController;

    public override async Task OnEnableAsync() {
        await IGameInteropProvider.Get().InitializeFromAttributesAsync(this);

        unsafe {
            raidFinderController = new AddonController<AddonRaidFinder> {
                AddonName = "RaidFinder",
                OnPreSetup = SetupRaidFinder,
                OnPostSetup = PostSetupRaidFinder,
                OnFinalize = FinalizeRaidFinder,
            };
        }

        await raidFinderController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await raidFinderController.DisposeAsyncSafe();
        raidFinderController = null;

        rebuildRendererNodes = null;
    }

    private unsafe void SetupRaidFinder(AddonRaidFinder* addon) {
        var textBoxNode = addon->AtkUnitBase.GetNodeById<AtkResNode>(60);
        if (textBoxNode is null) return;

        textBoxNode->Visible = false;

        var nineGridNode = addon->AtkUnitBase.GetNodeById<AtkNineGridNode>(47);
        if (nineGridNode is not null) {
            nineGridNode->AtkResNode.Position += new Vector2(0.0f, textBoxNode->Size.Y);
        }

        var matchingRequirementsSectionNode = addon->AtkUnitBase.GetNodeById<AtkResNode>(48);
        if (matchingRequirementsSectionNode is not null) {
            matchingRequirementsSectionNode->Position += new Vector2(0.0f, textBoxNode->Size.Y);
        }

        var purposeSectionNode = addon->AtkUnitBase.GetNodeById<AtkResNode>(52);
        if (purposeSectionNode is not null) {
            purposeSectionNode->Position += new Vector2(0.0f, textBoxNode->Size.Y);
        }

        var practiceSectionNode = addon->AtkUnitBase.GetNodeById<AtkResNode>(56);
        if (practiceSectionNode is not null) {
            practiceSectionNode->Position += new Vector2(0.0f, textBoxNode->Size.Y);
        }

        var listComponent = addon->AtkUnitBase.GetComponentById<AtkComponentList>(46);
        if (listComponent is not null) {

            ResizeRenderNodeLists(listComponent, (ushort)(listComponent->OwnerNode->AtkResNode.Height + textBoxNode->Size.Y));
        }
    }

    private unsafe void PostSetupRaidFinder(AddonRaidFinder* addon) {
        var textBoxNode = addon->AtkUnitBase.GetNodeById<AtkResNode>(60);
        if (textBoxNode is null) return;

        var listComponent = addon->AtkUnitBase.GetComponentById<AtkComponentList>(46);
        if (listComponent is not null) {

            var ownerNodeSize = listComponent->OwnerNode->AtkResNode.Size;
            listComponent->SetSize((ushort)ownerNodeSize.X, (ushort)(ownerNodeSize.Y + textBoxNode->Size.Y));
        }
    }

    private unsafe void FinalizeRaidFinder(AddonRaidFinder* addon) {
        var textBoxNode = addon->AtkUnitBase.GetNodeById<AtkResNode>(60);
        if (textBoxNode is null) return;

        textBoxNode->Visible = true;

        var nineGridNode = addon->AtkUnitBase.GetNodeById<AtkNineGridNode>(47);
        if (nineGridNode is not null) {
            nineGridNode->AtkResNode.Position -= new Vector2(0.0f, textBoxNode->Size.Y);
        }

        var matchingRequirementsSectionNode = addon->AtkUnitBase.GetNodeById<AtkResNode>(48);
        if (matchingRequirementsSectionNode is not null) {
            matchingRequirementsSectionNode->Position -= new Vector2(0.0f, textBoxNode->Size.Y);
        }

        var purposeSectionNode = addon->AtkUnitBase.GetNodeById<AtkResNode>(52);
        if (purposeSectionNode is not null) {
            purposeSectionNode->Position -= new Vector2(0.0f, textBoxNode->Size.Y);
        }

        var practiceSectionNode = addon->AtkUnitBase.GetNodeById<AtkResNode>(56);
        if (practiceSectionNode is not null) {
            practiceSectionNode->Position -= new Vector2(0.0f, textBoxNode->Size.Y);
        }

        var listComponent = addon->AtkUnitBase.GetComponentById<AtkComponentList>(46);
        if (listComponent is not null) {

            var ownerNodeSize = listComponent->OwnerNode->AtkResNode.Size;
            listComponent->SetSize((ushort)ownerNodeSize.X, (ushort)(ownerNodeSize.Y - textBoxNode->Size.Y));
        }
    }

    private unsafe void ResizeRenderNodeLists(AtkComponentList* list, ushort targetHeight) {
        for (var index = 0; index < list->NumCategoryRenderers; ++index) {
            var category = list->CategoryItemRendererList[index];
            var renderer = category.AtkComponentListItemRenderer;
            if (renderer is null) continue;

            var rendererHeight = renderer->OwnerNode->AtkResNode.Height;
            if (rendererHeight is 0) continue;

            var requiredCapacity = targetHeight / rendererHeight + 2;
            if (category.NodeCount >= requiredCapacity) continue;

            rebuildRendererNodes?.Invoke(list, (short)requiredCapacity, 0, 0);
        }
    }
}
