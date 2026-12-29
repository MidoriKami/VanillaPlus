using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Game;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.UI.Arrays;
using KamiToolKit.Controls.Builders;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using static FFXIVClientStructs.FFXIV.Client.UI.Misc.RaptureHotbarModule.HotbarUIIntermediate;
using Status = Lumina.Excel.Sheets.Status;

namespace VanillaPlus.Features.DoTHelper;

public class DoTHelper : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_DotHelper,
        Description = Strings.ModificationDescription_DotDurationOnActions,
        Authors = ["MidoriKami"],
        Type = ModificationType.UserInterface,
    };

    private readonly record struct AppliedStatus(uint ActionId, DateTime AppliedAt);
    private readonly record struct StatusKey(ulong TargetId, uint StatusId);

    private static readonly string[] ActionBarAddonNames = [
        "_ActionBar", "_ActionBar01", "_ActionBar02", "_ActionBar03", "_ActionBar04", "_ActionBar05",
        "_ActionBar06", "_ActionBar07", "_ActionBar08", "_ActionBar09", "_ActionCross", "_ActionDoubleCrossL", "_ActionDoubleCrossR",
    ];

    private DoTHelperConfig? config;
    private DoTHelperData? data;

    private Hook<ActionEffectHandler.Delegates.Receive>? actionEffectHook;

    private readonly HashSet<uint> checkedStatusIds = [];
    private readonly HashSet<uint> dotStatusIds = [];

    private readonly Dictionary<uint, float> activeStatuses = [];
    private readonly Dictionary<StatusKey, AppliedStatus> appliedStatusActions = [];

    public override async Task OnEnableAsync() {
        config = await DoTHelperConfig.Load();
        data = await DoTHelperData.Load();

        // We learn and cache DoTs but need to reset every game version to prevent stale data.
        var gameVersion = IDataManager.Get().GameData.Repositories.TryGetValue("ffxiv", out var repository) ? repository.Version : string.Empty;
        if (string.IsNullOrWhiteSpace(gameVersion) || !string.Equals(data.GameVersion, gameVersion, StringComparison.Ordinal)) {
            IPluginLog.Get().Info("Reseting DoT data due to game version mismatch.");
            data.GameVersion = gameVersion;
            data.ActionStatuses = [];
            data.StatusDurations = [];
            await data.Save();
        }

        unsafe {
            actionEffectHook = IGameInteropProvider.Get().HookFromAddress<ActionEffectHandler.Delegates.Receive>(
                ActionEffectHandler.MemberFunctionPointers.Receive,
                OnReceiveActionEffect
            );
        }

        await actionEffectHook.EnableAsync();

        IAddonLifecycle.Get().RegisterListener(AddonEvent.PreRequestedUpdate, ActionBarAddonNames, OnActionBarRequestedUpdate);
        IFramework.Get().Update += OnFrameworkUpdate;
    }

    public override async Task OnDisableAsync() {
        IFramework.Get().Update -= OnFrameworkUpdate;
        IAddonLifecycle.Get().UnregisterListener(OnActionBarRequestedUpdate);

        await actionEffectHook.DisposeAsync();
        actionEffectHook = null;

        activeStatuses.Clear();
        appliedStatusActions.Clear();

        config = null;
        data = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .CheckboxRow(Strings.DoTHelper_LabelShowRemainingDotTimeAsRechargeTime, config?.ShowTextCountdown ?? false, newValue => {
            config?.ShowTextCountdown = newValue;
            config?.Save();
        });

    private unsafe void OnReceiveActionEffect(uint casterEntityId, Character* casterPtr, Vector3* targetPos, ActionEffectHandler.Header* header, ActionEffectHandler.TargetEffects* effects, GameObjectId* targetEntityIds) {
        actionEffectHook!.Original(casterEntityId, casterPtr, targetPos, header, effects, targetEntityIds);
        if (header is null) return;
        if (effects is null) return;
        if (targetEntityIds is null) return;

        try {
            if (IObjectTable.Get().LocalPlayer is not { EntityId: var playerEntityId }) return;
            if (casterEntityId != playerEntityId) return;
            if (header->ActionId is 0) return;

            var actionId = ActionManager.Instance()->GetAdjustedActionId(header->ActionId);
            var appliedAt = DateTime.UtcNow;
            for (var targetIndex = 0; targetIndex < header->NumTargets; targetIndex++) {
                var targetId = targetEntityIds[targetIndex].Id;
                if (targetId is 0) continue;

                var targetEffects = effects[targetIndex].Effects;

                foreach (var effect in targetEffects) {
                    if (effect.Type is not 0x0E) continue;

                    var statusId = (uint)effect.Value;
                    if (statusId is 0) continue;

                    var statusKey = new StatusKey(targetId, statusId);
                    appliedStatusActions[statusKey] = new AppliedStatus(actionId, appliedAt);
                    IPluginLog.Get().Verbose($"Observed action-effect status application {statusId} from action {actionId} on target {targetId}.");
                }
            }
        }
        catch (Exception exception) {
            IPluginLog.Get().Error(exception, "Failed to process a resolved action effect.");
        }
    }

    private void OnActionBarRequestedUpdate(AddonEvent type, AddonArgs args) {
        var actionBarIndex = Array.IndexOf(ActionBarAddonNames, args.AddonName);
        if (actionBarIndex < 0) return;

        if (actionBarIndex >= 10) {
            for (var hotbarIndex = 10; hotbarIndex < 18; hotbarIndex++) {
                UpdateHotbar(hotbarIndex);
            }
        }
        else {
            UpdateHotbar(actionBarIndex);
        }
    }

    private unsafe void UpdateHotbar(int hotbarIndex) {
        if (config is null) return;
        if (data is null) return;

        var hotbarNumberArray = ActionBarNumberArray.Instance();
        var slots = hotbarNumberArray->Bars[hotbarIndex].Slots;

        foreach (ref var slotData in slots) {
            if (slotData.Type is not SlotType.Action) continue;

            var actionId = slotData.ActionId;
            if (actionId is 0) continue;

            var adjustedActionId = ActionManager.Instance()->GetAdjustedActionId(actionId);

            if (!data.ActionStatuses.TryGetValue(adjustedActionId, out var statusIds)) continue;

            var remainingTime = float.MaxValue;
            var duration = 0.0f;
            foreach (var statusId in statusIds) {
                if (!data.StatusDurations.TryGetValue(statusId, out var statusDuration)) continue;
                if (statusDuration <= 0.0f) continue;
                if (!activeStatuses.TryGetValue(statusId, out var statusRemainingTime)) continue;
                if (statusRemainingTime <= 0.0f) continue;
                if (statusRemainingTime >= remainingTime) continue;

                remainingTime = statusRemainingTime;
                duration = statusDuration;
            }

            if (duration <= 0.0f) continue;
            if (Math.Abs(remainingTime - float.MaxValue) < 0.01f) continue;

            var remainingPercent = Math.Clamp((int)Math.Round(remainingTime / duration * 100.0f), 0, 100);

            slotData.MaxCharges = 1;
            slotData.ChargesCooldownPercent = remainingPercent;
            slotData.RechargeTime = config.ShowTextCountdown ? (int)Math.Ceiling(remainingTime) : 0;
        }
    }

    private void OnFrameworkUpdate(IFramework framework) {
        if (IObjectTable.Get().LocalPlayer is not { GameObjectId: var playerId }) {
            activeStatuses.Clear();
            appliedStatusActions.Clear();
            return;
        }

        RemoveExpiredApplications(DateTime.UtcNow);
        LearnAppliedStatuses(playerId);
        UpdateActiveStatuses(playerId);
    }

    private void RemoveExpiredApplications(DateTime now) {
        List<StatusKey> expiredApplications = [];

        foreach (var application in appliedStatusActions) {
            if (now - application.Value.AppliedAt > TimeSpan.FromSeconds(10.0)) {
                expiredApplications.Add(application.Key);
            }
        }

        foreach (var statusKey in expiredApplications) {
            appliedStatusActions.Remove(statusKey);
        }
    }

    private void LearnAppliedStatuses(ulong playerId) {
        List<StatusKey> learnedApplications = [];

        foreach (var application in appliedStatusActions) {
            var statusKey = application.Key;
            if (IObjectTable.Get().SearchById(statusKey.TargetId) is not IBattleChara actor) continue;

            foreach (var status in actor.StatusList) {
                if (status.StatusId != statusKey.StatusId) continue;
                if (status.SourceId != playerId) continue;
                if (status.RemainingTime <= 0.0f) continue;

                LearnStatus(statusKey.StatusId, application.Value.ActionId, status.RemainingTime);
                learnedApplications.Add(statusKey);
                break;
            }
        }

        foreach (var statusKey in learnedApplications) {
            appliedStatusActions.Remove(statusKey);
        }
    }

    private void UpdateActiveStatuses(ulong playerId) {
        activeStatuses.Clear();
        if (ITargetManager.Get().GetTarget() is not { } target) return;

        foreach (var status in target.StatusList) {
            if (status.SourceId != playerId) continue;
            if (status.RemainingTime <= 0.0f) continue;

            activeStatuses[status.StatusId] = status.RemainingTime;
        }
    }

    private void LearnStatus(uint statusId, uint actionId, float remainingTime) {
        if (!IsDamageOverTimeStatus(statusId)) return;
        if (data is null) return;

        if (!data.ActionStatuses.TryGetValue(actionId, out var actionStatuses)) {
            actionStatuses = [];
            data.ActionStatuses[actionId] = actionStatuses;
        }

        var associationAdded = actionStatuses.Add(statusId);
        var learnedDuration = Math.Max(1.0f, (float)Math.Ceiling(remainingTime));
        var durationUpdated = !data.StatusDurations.TryGetValue(statusId, out var knownDuration) || learnedDuration > knownDuration;
        if (!durationUpdated && !associationAdded) return;

        if (durationUpdated) {
            data.StatusDurations[statusId] = learnedDuration;
        }

        var storedDuration = data.StatusDurations[statusId];
        data.Save();

        IPluginLog.Get().Debug($"Learned DoT status {statusId} from action {actionId} with duration {storedDuration} seconds.");
    }

    private bool IsDamageOverTimeStatus(uint statusId) {
        if (!checkedStatusIds.Add(statusId)) return dotStatusIds.Contains(statusId);

        var status = IDataManager.Get().GetExcelSheet<Status>(ClientLanguage.English).GetRowOrDefault(statusId);
        if (status is not { } statusRow) return false;

        if (statusRow.Description.ToString().Contains("damage over time", StringComparison.OrdinalIgnoreCase)) {
            dotStatusIds.Add(statusId);
        }
        else {
            IPluginLog.Get().Verbose($"Ignored status {statusId} for DoT learning because its description is not classified as damage over time.");
        }

        return dotStatusIds.Contains(statusId);
    }
}
