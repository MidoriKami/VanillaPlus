using System;
using System.Drawing;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Hooking;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using Action = Lumina.Excel.Sheets.Action;

namespace VanillaPlus.Features.PositionalHelper;

public class PositionalHelper : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_PositionalHelper,
        Description = Strings.ModificationDescription_PositionalHelper,
        Authors = ["MidoriKami"],
        Type = ModificationType.NewOverlay,
        IsExperimental = true,
    };

    private PositionalHelperData? data;
    private PositionalHelperConfig? config;

    private Hook<ActionEffectHandler.Delegates.Receive>? actionEffectHook;

    private PositionalHelperInfoNode? infoNode;

    private bool wasInCombat;
    private int positionalHits;
    private int positionalMisses;

    public override async Task OnEnableAsync() {
        data = await PositionalHelperData.Load();
        config = await PositionalHelperConfig.Load();

        var gameVersion = IDataManager.Get().GameData.Repositories.TryGetValue("ffxiv", out var repository) ? repository.Version : string.Empty;
        if (gameVersion != data.GameVersion) {
            IPluginLog.Get().Debug($"Reset positional learner data on enable for game data version '{gameVersion}', clearing {data.PotencyData.Count} action-level mappings.");
            data.GameVersion = gameVersion;
            data.PotencyData.Clear();
            await data.Save();
        }

        if (config.Position == Vector2.Zero) {
            unsafe {
                var screenSize = (Vector2)AtkStage.Instance()->ScreenSize;
                config.Position = new Vector2((screenSize.X - 420.0f) / 2.0f, screenSize.Y * 0.68f);
            }
        }

        await INativeOverlayProvider.Get().AddNodeAsync(() => infoNode = new PositionalHelperInfoNode {
            Config = config,
            Size = new Vector2(420.0f, 38.0f),
            Position = config.Position,
            OnMoveComplete = thisNode => {
                config.Position = thisNode.Position;
                config.Save();
            },
        }, 4);

        unsafe {
            actionEffectHook = IGameInteropProvider.Get().HookFromAddress<ActionEffectHandler.Delegates.Receive>(
                ActionEffectHandler.MemberFunctionPointers.Receive,
                OnReceiveActionEffect
            );
        }

        await actionEffectHook.EnableAsync();

        wasInCombat = ICondition.Get().IsInCombat;

        IFramework.Get().Update += OnFrameworkUpdate;
    }

    public override async Task OnDisableAsync() {
        IFramework.Get().Update -= OnFrameworkUpdate;

        await actionEffectHook.DisposeAsync();
        actionEffectHook = null;

        await INativeOverlayProvider.Get().DisposeNodeAsync(infoNode, 4);
        infoNode = null;

        wasInCombat = false;
        positionalHits = 0;
        positionalMisses = 0;

        data = null;
        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .CheckboxRow(Strings.PositionalHelper_ShowLearned, config?.ShowLearned ?? true, newValue => {
            config?.ShowLearned = newValue;
            config?.Save();
        })
        .CheckboxRow(Strings.PositionalHelper_ShowHits, config?.ShowHit ?? true, newValue => {
            config?.ShowHit = newValue;
            config?.Save();
        })
        .CheckboxRow(Strings.PositionalHelper_ShowMisses, config?.ShowMiss ?? true, newValue => {
            config?.ShowMiss = newValue;
            config?.Save();
        })
        .CheckboxRow(Strings.PositionalHelper_ShowChatMessage, config?.ShowChatMessage ?? true, newValue => {
            config?.ShowChatMessage = newValue;
            config?.Save();
        })
        .CheckboxRow(Strings.PositionalHelper_EnableMoving, config?.IsMoveable ?? false, newValue => {
            config?.IsMoveable = newValue;
            config?.Save();
        });

    private void OnFrameworkUpdate(IFramework framework) {
        var isInCombat = ICondition.Get().IsInCombat;

        if (wasInCombat && !isInCombat) {
            var attempts = positionalHits + positionalMisses;
            if (attempts is not 0 && (config?.ShowChatMessage ?? true)) {
                var hitRatio = (float)positionalHits / attempts;
                var message = Strings.PositionalHelper_CombatHitRatioMessage.Format(positionalHits, attempts, hitRatio * 100.0f);

                using var builder = new RentedSeStringBuilder();
                var chatMessage = builder
                    .PushColorRgba(GetHitRatioColor(hitRatio))
                    .Append(message)
                    .PopColor()
                    .ToReadOnlySeString();

                IChatGui.Get().Print(chatMessage.ToDalamudString(), "VanillaPlus");
            }
        }
        else if (!wasInCombat && isInCombat) {
            positionalHits = 0;
            positionalMisses = 0;
        }

        wasInCombat = isInCombat;
    }

    private unsafe void OnReceiveActionEffect(uint casterEntityId, Character* casterPtr, Vector3* targetPos, ActionEffectHandler.Header* header, ActionEffectHandler.TargetEffects* effects, GameObjectId* targetEntityIds) {
        var actionManager = ActionManager.Instance();
        var comboActionId = actionManager->Combo.Action;
        var comboTimer = actionManager->Combo.Timer;

        actionEffectHook!.Original(casterEntityId, casterPtr, targetPos, header, effects, targetEntityIds);

        var hasModifiedData = false;

        try {
            if (data is null) return;

            var localPlayer = IObjectTable.Get().LocalPlayer;
            if (localPlayer is null) return;
            if (casterEntityId != localPlayer.EntityId) return;

            var actionId = actionManager->GetAdjustedActionId(header->ActionId);

            var actionData = IDataManager.Get().GetExcelSheet<Action>().GetRowOrDefault(actionId);
            if (actionData is not { ClassJobLevel: not 0 } actionRow) return;

            var actionLevel = (int)actionRow.ClassJobLevel;
            var requiredComboActionId = actionManager->GetAdjustedActionId(actionRow.ActionCombo.RowId);
            var adjustedComboActionId = actionManager->GetAdjustedActionId(comboActionId);
            var isComboed = requiredComboActionId is not 0 && comboTimer > 0.0f && adjustedComboActionId == requiredComboActionId;

            if (!data.PotencyData.TryGetValue(actionLevel, out var levelActions)) {
                levelActions = [];
                data.PotencyData[actionLevel] = levelActions;
            }

            var learningCueShown = false;
            for (var targetIndex = 0; targetIndex < header->NumTargets; targetIndex++) {
                var targetId = targetEntityIds[targetIndex].Id;
                if (targetId is 0 or 0xE0000000) continue;

                var targetEffects = effects[targetIndex].Effects;
                if (!HasDamageEffect(targetEffects)) continue;

                if (!levelActions.TryGetValue(actionId, out var actionEvidence)) {
                    actionEvidence = new PositionalData();
                    levelActions[actionId] = actionEvidence;
                }

                foreach (var effect in targetEffects) {
                    if (effect.Type is not 0x03) continue;

                    var potency = (int)effect.Param2;
                    if (potency < 0) continue;

                    var wasLearned = IsLearned(actionEvidence, isComboed);
                    var outcome = AddPotencySample(actionEvidence, potency, isComboed, out var newPotencyAdded);
                    var learnedNow = !wasLearned && IsLearned(actionEvidence, isComboed);
                    hasModifiedData |= newPotencyAdded;

                    if (newPotencyAdded) {
                        IPluginLog.Get().Debug($"Added positional potency value: action={actionId}, actionLevel={actionLevel}, comboed={isComboed}, potency={potency}.");
                    }

                    if (outcome is PositionalHitOutcome.Unknown) continue;

                    RecordHit(outcome);

                    if (learnedNow && (config?.ShowLearned ?? true)) {
                        IPluginLog.Get().Debug($"Learned positional mapping: action={actionId}, actionLevel={actionLevel}, comboed={isComboed}.");
                        infoNode?.ShowLearned(actionRow.Name.ToString(), isComboed);
                        learningCueShown = true;
                    }
                    else if (!learningCueShown) {
                        if (outcome is PositionalHitOutcome.Success && (config?.ShowHit ?? true)) {
                            infoNode?.Show(actionRow.Name.ToString(), true);
                        }
                        else if (outcome is PositionalHitOutcome.Miss && (config?.ShowMiss ?? true)) {
                            infoNode?.Show(actionRow.Name.ToString(), false);
                        }
                    }
                }
            }

            if (hasModifiedData) {
                data.Save();
            }
        }
        catch (Exception exception) {
            IPluginLog.Get().Error(exception, "Failed to process a resolved positional action effect.");
        }
    }

    private static bool HasDamageEffect(Span<ActionEffectHandler.Effect> targetEffects) {
        foreach (var effect in targetEffects) {
            if (effect.Type is 0x03) {
                return true;
            }
        }

        return false;
    }

    private static PositionalHitOutcome AddPotencySample(PositionalData data, int potency, bool isComboed, out bool newPotencyAdded) {
        if (potency < 0) {
            newPotencyAdded = false;
            return PositionalHitOutcome.Unknown;
        }

        var potencyValues = isComboed ? data.ComboedPotencyValues : data.UncomboPotencyValues;
        newPotencyAdded = potencyValues.Add(potency);

        return EvaluatePotencyHit(data, potency, isComboed);
    }

    private static PositionalHitOutcome EvaluatePotencyHit(PositionalData data, int potency, bool isComboed) {
        if (potency < 0) return PositionalHitOutcome.Unknown;

        var potencyValues = isComboed ? data.ComboedPotencyValues : data.UncomboPotencyValues;

        if (!potencyValues.Contains(potency)) return PositionalHitOutcome.Unknown;
        if (!IsLearned(data, isComboed)) return PositionalHitOutcome.Unknown;

        var highestPotency = int.MinValue;
        foreach (var observedPotency in potencyValues) {
            if (observedPotency > highestPotency) {
                highestPotency = observedPotency;
            }
        }

        return potency == highestPotency ? PositionalHitOutcome.Success : PositionalHitOutcome.Miss;
    }

    /// <summary>
    /// An action is learned when two or more distinct potency values have been observed.
    /// Comboed and uncomboed values are stored separately.
    /// </summary>
    private static bool IsLearned(PositionalData data, bool isComboed) {
        var potencyValues = isComboed ? data.ComboedPotencyValues : data.UncomboPotencyValues;
        return potencyValues.Count >= 2;
    }

    private void RecordHit(PositionalHitOutcome outcome) {
        if (!ICondition.Get().IsInCombat) return;

        if (!wasInCombat) {
            positionalHits = 0;
            positionalMisses = 0;
            wasInCombat = true;
        }

        if (outcome is PositionalHitOutcome.Success) {
            positionalHits++;
        }
        else if (outcome is PositionalHitOutcome.Miss) {
            positionalMisses++;
        }
    }

    private static Vector4 GetHitRatioColor(float hitRatio) => hitRatio switch {
        >= 0.75f => KnownColor.MediumSeaGreen.Vector(),
        >= 0.5f => KnownColor.Gold.Vector(),
        _ => KnownColor.LightCoral.Vector(),
    };

    private enum PositionalHitOutcome {
        Unknown,
        Success,
        Miss,
    }
}
