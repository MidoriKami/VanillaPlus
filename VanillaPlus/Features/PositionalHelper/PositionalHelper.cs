using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Dalamud.Game;
using Dalamud.Hooking;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using Action = Lumina.Excel.Sheets.Action;
using ActionTransient = Lumina.Excel.Sheets.ActionTransient;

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

    private Hook<ActionManager.Delegates.UseActionLocation>? actionUseHook;
    private Hook<ActionEffectHandler.Delegates.Receive>? actionEffectHook;

    private UsedActionData? lastUsedAction;

    private PositionalHelperInfoNode? infoNode;

    private bool wasInCombat;
    private int positionalHits;
    private int positionalMisses;

    public override async Task OnEnableAsync() {
        data = await PositionalHelperData.Load();
        config = await PositionalHelperConfig.Load();

        var gameVersion = IDataManager.Get().GameData.Repositories.TryGetValue("ffxiv", out var repository) ? repository.Version : string.Empty;
        if (gameVersion != data.GameVersion) {
            data.PositionalActions = GeneratePositionalActionList();
            data.GameVersion = gameVersion;
            await data.Save();
        }

        if (config.Position == Vector2.Zero) {
            unsafe {
                var screenSize = (Vector2)AtkStage.Instance()->ScreenSize;
                var overlaySize = new Vector2(420.0f, 38.0f) * Math.Clamp(config.Scale, 0.5f, 3.0f);
                config.Position = new Vector2((screenSize.X - overlaySize.X) / 2.0f, screenSize.Y * 0.68f);
            }
        }

        await INativeOverlayProvider.Get().AddNodeAsync(() => infoNode = new PositionalHelperInfoNode {
            Config = config,
            Size = new Vector2(420.0f, 38.0f),
            Scale = new Vector2(config.Scale, config.Scale),
            Position = config.Position,
            OnMoveComplete = thisNode => {
                config.Position = thisNode.Position;
                config.Save();
            },
        }, 4);

        unsafe {
            actionUseHook = IGameInteropProvider.Get().HookFromAddress<ActionManager.Delegates.UseActionLocation>(
                ActionManager.MemberFunctionPointers.UseActionLocation,
                OnUseActionLocation
            );
        }

        await actionUseHook.EnableAsync();

        unsafe {
            actionEffectHook = IGameInteropProvider.Get().HookFromAddress<ActionEffectHandler.Delegates.Receive>(
                ActionEffectHandler.MemberFunctionPointers.Receive,
                OnReceiveActionEffect
            );
        }

        await actionEffectHook.EnableAsync();

        IFramework.Get().Update += OnFrameworkUpdate;
    }

    public override async Task OnDisableAsync() {
        IFramework.Get().Update -= OnFrameworkUpdate;

        await actionUseHook.DisposeAsync();
        actionUseHook = null;

        await actionEffectHook.DisposeAsync();
        actionEffectHook = null;

        await INativeOverlayProvider.Get().DisposeNodeAsync(infoNode, 4);
        infoNode = null;

        wasInCombat = false;
        positionalHits = 0;
        positionalMisses = 0;

        lastUsedAction = null;

        data = null;
        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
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
        .CheckboxRow(Strings.PositionalHelper_EnablePreview, config?.EnablePreview ?? false, newValue => {
            config?.EnablePreview = newValue;
            config?.Save();
        })
        .CheckboxRow(Strings.PositionalHelper_EnableMoving, config?.IsMoveable ?? false, newValue => {
            config?.IsMoveable = newValue;
            config?.Save();
        })
        .Spacer(10.0f)
        .TextCentered(Strings.PositionalHelper_CategoryVisualStyle, 18)
        .Spacer(2.0f)
        .Separator()
        .Spacer(6.0f)
        .FloatSliderRow(Strings.PositionalHelper_LabelScale, config?.Scale ?? 1.0f, 0.5f, 3.0f, newValue => {
            config?.Scale = newValue;
            config?.IsStyleDirty = true;
            config?.Save();
        }, configureSlider: slider => slider.Step = 0.05f)
        .IntSliderRow(Strings.PositionalHelper_LabelFontSize, config?.FontSize ?? 24, 8, 48, newValue => {
            config?.FontSize = newValue;
            config?.IsStyleDirty = true;
            config?.Save();
        }, configureSlider: slider => slider.Step = 1)
        .CheckboxRow(Strings.PositionalHelper_TextGlare, config?.TextGlare ?? true, newValue => {
            config?.TextGlare = newValue;
            config?.IsStyleDirty = true;
            config?.Save();
        })
        .ColorEditRow(Strings.PositionalHelper_HitColor, config?.HitColor ?? KnownColor.ForestGreen.Vector(), KnownColor.ForestGreen.Vector(), newValue => {
            config?.HitColor = newValue;
            config?.IsStyleDirty = true;
            config?.Save();
        })
        .ColorEditRow(Strings.PositionalHelper_MissColor, config?.MissColor ?? KnownColor.OrangeRed.Vector(), KnownColor.OrangeRed.Vector(), newValue => {
            config?.MissColor = newValue;
            config?.IsStyleDirty = true;
            config?.Save();
        })
        .ColorEditRow(Strings.PositionalHelper_LabelTextOutline, config?.TextOutlineColor ?? KnownColor.Black.Vector(), KnownColor.Black.Vector(), newValue => {
            config?.TextOutlineColor = newValue;
            config?.IsStyleDirty = true;
            config?.Save();
        })
        .ComboRow(Strings.PositionalHelper_LabelFont, [.. Enum.GetValues<FontType>().Distinct()], config?.FontType ?? FontType.Axis, newValue => {
            config?.FontType = newValue;
            config?.IsStyleDirty = true;
            config?.Save();
        }, value => value.Description);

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

    private unsafe bool OnUseActionLocation(ActionManager* actionManager, ActionType actionType, uint actionId, ulong targetId, Vector3* location, uint extraParam, byte a7) {
        var result = actionUseHook!.Original(actionManager, actionType, actionId, targetId, location, extraParam, a7);

        try {
            if (data is null) return result;
            lastUsedAction = null;

            if (!data.PositionalActions.TryGetValue(actionId, out var positionalSide)) return result;

            var targetObject = GameObjectManager.Instance()->Objects.GetObjectByEntityId((uint) targetId);
            if (targetObject is null) return result;

            var targetCharacter = targetObject->GetAsCharacter();
            if (targetCharacter is null) return result;

            // If target ignores positionals, basically if it has inverted nipple target indicator.
            var targetFlags = Marshal.ReadByte((nint)targetCharacter, 0x236C);
            if ((targetFlags & 8) != 0) return result;

            var playerObject = Control.GetLocalPlayer();
            if (playerObject is null) return result;

            // True North
            if (playerObject->StatusManager.HasStatus(1250)) return result;

            lastUsedAction = new UsedActionData(
                actionId,
                actionManager->LastUsedActionSequence,
                EvaluatePosition(
                    positionalSide,
                    playerObject->Position,
                    targetObject->Position,
                    ToDegrees(targetObject->Rotation)
                )
            );
        }
        catch (Exception e) {
            IPluginLog.Get().Exception(e);
        }

        return result;
    }

    private unsafe void OnReceiveActionEffect(uint casterEntityId, Character* casterPtr, Vector3* targetPos, ActionEffectHandler.Header* header, ActionEffectHandler.TargetEffects* effects, GameObjectId* targetEntityIds) {
        actionEffectHook!.Original(casterEntityId, casterPtr, targetPos, header, effects, targetEntityIds);

        try {
            if (config is null) return;
            if (lastUsedAction is null) return;
            if (Control.Instance()->LocalPlayerEntityId != casterEntityId) return;
            if (header->SourceSequence != lastUsedAction.SequenceId) return;

            switch (lastUsedAction.PositionalOutcome) {
                case PositionalOutcome.Hit:
                    positionalHits++;

                    if (config.ShowHit) {
                        infoNode?.Show(lastUsedAction.ActionName, true);
                    }
                    break;

                case PositionalOutcome.Miss:
                    positionalMisses++;

                    if (config.ShowMiss) {
                        infoNode?.Show(lastUsedAction.ActionName, false);
                    }
                    break;
            }
        }
        catch (Exception e) {
            IPluginLog.Get().Exception(e);
        }
    }

    private static Dictionary<uint, PositionalSide> GeneratePositionalActionList() {
        var transientActions = IDataManager.Get().GetExcelSheet<ActionTransient>(ClientLanguage.English);
        Dictionary<uint, PositionalSide> positionalActions = [];

        foreach (var action in IDataManager.Get().GetExcelSheet<Action>(ClientLanguage.English)) {
            if (transientActions.GetRowOrDefault(action.RowId) is not { } transientAction) continue;

            var description = transientAction.Description.ToString();

            var requiresRear = description.Contains("from a target's rear", StringComparison.OrdinalIgnoreCase)
                               || description.Contains("rear combo potency", StringComparison.OrdinalIgnoreCase);

            var requiresFlank = description.Contains("from a target's flank", StringComparison.OrdinalIgnoreCase)
                                || description.Contains("flank combo potency", StringComparison.OrdinalIgnoreCase);

            if (requiresRear == requiresFlank) continue;

            positionalActions[action.RowId] = requiresRear ? PositionalSide.Rear : PositionalSide.Flank;
        }

        return positionalActions;
    }

    private static PositionalOutcome EvaluatePosition(PositionalSide side, Vector3 playerPosition, Vector3 targetPosition, float targetRotationDegrees) {
        var offsetX = playerPosition.X - targetPosition.X;
        var offsetZ = playerPosition.Z - targetPosition.Z;
        if (offsetX * offsetX + offsetZ * offsetZ < 0.01f) return PositionalOutcome.Unknown;

        var angleFromFrontDegrees = MathF.Abs(MathF.IEEERemainder(ToDegrees(MathF.Atan2(offsetX, offsetZ)) - targetRotationDegrees, 360.0f));

        var isInRequiredSide = side is PositionalSide.Rear
                                   ? angleFromFrontDegrees > 135.0f
                                   : angleFromFrontDegrees is > 45.0f and < 135.0f;

        return isInRequiredSide ? PositionalOutcome.Hit : PositionalOutcome.Miss;
    }

    private static float ToDegrees(float angleInRadians)
        => angleInRadians * (180.0f / MathF.PI);

    private static Vector4 GetHitRatioColor(float hitRatio) => hitRatio switch {
        >= 0.75f => KnownColor.MediumSeaGreen.Vector(),
        >= 0.5f => KnownColor.Gold.Vector(),
        _ => KnownColor.LightCoral.Vector(),
    };
}
