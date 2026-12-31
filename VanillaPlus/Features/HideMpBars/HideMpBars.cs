using System.Collections.Generic;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Group;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Services.Controllers;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.HideMpBars;

public class HideMpBars : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_HideMpBars,
        Description = Strings.ModificationDescription_HideMpBars,
        Type = ModificationType.UserInterface,
        Authors = ["MidoriKami"],
        Tags = ["Party List"],
    };

    private List<uint>? manaUsingClassJobs;

    private AddonController<AddonPartyList>? partyListController;
    private AddonController<AddonParameterWidget>? paramController;

    private HideMpBarsConfig? config;

    public override async Task OnEnableAsync() {
        config = await HideMpBarsConfig.Load();

        manaUsingClassJobs = [.. IDataManager.Get().GetManaUsingClassJobs()];

        unsafe {
            partyListController = new AddonController<AddonPartyList> {
                AddonName = "_PartyList",
                OnPreUpdate = UpdatePartyList,
                OnFinalize = ResetPartyList,
            };
        }

        await partyListController.EnableAsync();

        unsafe {
            paramController = new AddonController<AddonParameterWidget> {
                AddonName = "_ParameterWidget",
                OnPreUpdate = UpdateParamWidget,
                OnFinalize = ResetParamWidget,
            };
        }

        await paramController.EnableAsync();

        IClientState.Get().EnterPvP += OnEnterPvP;
    }

    public override async Task OnDisableAsync() {
        IClientState.Get().EnterPvP -= OnEnterPvP;

        await partyListController.DisposeAsyncSafe();
        partyListController = null;

        await paramController.DisposeAsyncSafe();
        paramController = null;

        manaUsingClassJobs = null;
        config = null;
    }

    public override unsafe void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .TextCentered(Strings.Common_Settings, 18)
        .Spacer(2.0f)
        .Separator()
        .Spacer(6.0f)
        .CheckboxRow(Strings.HideMpBars_LabelHidePartyList, config?.HidePartyList ?? true, newValue => {
            config?.HidePartyList = newValue;
            config?.Save();
            ResetPartyList();
        })
        .CheckboxRow(Strings.HideMpBars_LabelHideParameterWidget, config?.HideParamWidget ?? false, newValue => {
            config?.HideParamWidget = newValue;
            config?.Save();
            ResetParamWidget();
        });

    private static unsafe void OnEnterPvP() {
        ResetParamWidget();
        ResetPartyList();
    }

    private unsafe void UpdatePartyList(AddonPartyList* addon) {
        if (IClientState.Get().IsPvP) return;
        if (manaUsingClassJobs is null) return;
        if (IObjectTable.Get().LocalPlayer is not { ClassJob: { IsValid: true, Value: var classJob }, EntityId: var playerId } localPlayer) return;

        var isEnabled = config is { HidePartyList: true };

        if (GroupManager.Instance()->MainGroup.MemberCount is 0) {
            var mpGaugeNode = addon->PartyMembers[0].MPGaugeBar->OwnerNode;
            mpGaugeNode->ToggleVisibility(!isEnabled || manaUsingClassJobs.Contains(localPlayer.ClassJob.RowId) || classJob.IsNonCombatant);
        }
        else {
            foreach (var hudMember in AgentHUD.Instance()->PartyMemberSpan) {
                if (hudMember.Value->EntityId is 0) continue;
                if (hudMember.Value->EntityId == playerId && (classJob.IsCrafter || classJob.IsGatherer)) continue;
                if (hudMember.Value->Object is null) continue;

                var mpGaugeNode = addon->PartyMembers[hudMember.Value->Index].MPGaugeBar->OwnerNode;
                mpGaugeNode->ToggleVisibility(!isEnabled || manaUsingClassJobs.Contains(hudMember.Value->Object->ClassJob));
            }
        }
    }

    private unsafe void UpdateParamWidget(AddonParameterWidget* addon) {
        if (IClientState.Get().IsPvP) return;
        if (manaUsingClassJobs is null) return;
        if (IObjectTable.Get().LocalPlayer is not { ClassJob: { IsValid: true, Value: var classJob } }) return;

        var isEnabled = config is { HideParamWidget: true };

        var paramElement = addon->GetNodeById(4);
        if (paramElement is null) return;

        paramElement->ToggleVisibility(!isEnabled || manaUsingClassJobs.Contains(classJob.RowId) || classJob.IsNonCombatant);
    }

    private static unsafe void ResetPartyList(AddonPartyList* addon = null) {
        if (addon is null) {
            addon = IGameGui.Get().GetAddonByName<AddonPartyList>("_PartyList");
        }
        if (addon is null) return;

        foreach (var member in addon->PartyMembers) {
            member.MPGaugeBar->OwnerNode->ToggleVisibility(true);
        }
    }

    private static unsafe void ResetParamWidget(AddonParameterWidget* addon = null) {
        if (addon is null) {
            addon = IGameGui.Get().GetAddonByName<AddonParameterWidget>("_ParameterWidget");
        }
        if (addon is null) return;

        var paramElement = addon->GetNodeById(4);
        if (paramElement is null) return;

        paramElement->ToggleVisibility(true);
    }
}
