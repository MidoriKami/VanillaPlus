using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Arrays.Common;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using static FFXIVClientStructs.FFXIV.Client.UI.Misc.RaptureHotbarModule.HotbarUIIntermediate;
using Action = Lumina.Excel.Sheets.Action;

namespace VanillaPlus.Features.FadeUnavailableActions;

public class FadeUnavailableActions : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_FadeUnavailableActions,
        Description = Strings.ModificationDescription_FadeUnavailableActions,
        ImageName = "FadeUnavailableActions.png",
        Authors = ["MidoriKami"],
        Type = ModificationType.UserInterface,
        CompatibilityModule = new SimpleTweaksCompatibilityModule("UiAdjustments@FadeUnavailableActions", "1.14.0.2"),
    };

    private Hook<AddonActionBarBase.Delegates.UpdateHotbarSlot>? onHotBarSlotUpdateHook;

    private Dictionary<uint, Action?>? actionCache;

    private FadeUnavailableActionsConfig? config;

    public override async Task OnEnableAsync() {
        actionCache = [];

        config = await FadeUnavailableActionsConfig.Load();

        unsafe {
            onHotBarSlotUpdateHook = IGameInteropProvider.Get().HookFromAddress<AddonActionBarBase.Delegates.UpdateHotbarSlot>(AddonActionBarBase.MemberFunctionPointers.UpdateHotbarSlot, OnHotBarSlotUpdate);
        }

        await onHotBarSlotUpdateHook.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await onHotBarSlotUpdateHook.DisposeAsync();
        onHotBarSlotUpdateHook = null;

        actionCache = null;
        config = null;

        await IFramework.Get().Run(ResetAllHotbars);
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.FadeUnavailableActions_CategoryStyleSettings, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .Row(Strings.FadeUnavailableActions_LabelFadePercentage, sliderBuilder => sliderBuilder
                .IntSlider(config?.FadePercentage ?? 70, 0, 90, newValue => {
                    config?.FadePercentage = newValue;
                    config?.Save();
                }))
            .Row(Strings.FadeUnavailableActions_LabelReddenPercentage, sliderBuilder => sliderBuilder
                .IntSlider(config?.ReddenPercentage ?? 50, 5, 100, newValue => {
                    config?.ReddenPercentage = newValue;
                    config?.Save();
                }))
            .TextCentered(Strings.FadeUnavailableActions_CategoryFeatureToggles, 18)
            .Spacer(10.0f)
            .Separator()
            .Spacer(6.0f)
            .CheckboxRow(Strings.FadeUnavailableActions_LabelApplyToFrame, config?.ApplyToFrame ?? true, newValue => {
                config?.ApplyToFrame = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.FadeUnavailableActions_LabelApplyToSync, config?.ApplyToSyncActions ?? false, newValue => {
                config?.ApplyToSyncActions = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.FadeUnavailableActions_LabelReddenOutOfRange, config?.ReddenOutOfRange ?? true, newValue => {
                config?.ReddenOutOfRange = newValue;
                config?.Save();
            }));

    private unsafe void OnHotBarSlotUpdate(AddonActionBarBase* addon, ActionBarSlot* hotBarSlotData, NumberArrayData* numberArray, StringArrayData* stringArray, int numberArrayIndex, int stringArrayIndex) {
        try {
            ProcessHotBarSlot(hotBarSlotData, numberArray, numberArrayIndex);
        }
        catch (Exception e) {
            IPluginLog.Get().Exception(e);
        } finally {
            onHotBarSlotUpdateHook!.Original(addon, hotBarSlotData, numberArray, stringArray, numberArrayIndex, stringArrayIndex);
        }
    }

    private unsafe void ProcessHotBarSlot(ActionBarSlot* hotBarSlotData, NumberArrayData* numberArray, int numberArrayIndex) {
        if (config is null) return;
        if (IObjectTable.Get().LocalPlayer is { IsCasting: true }) return;

        var numberArrayData = (ActionBarSlotNumberArray*)&numberArray->IntArray[numberArrayIndex];

        if (numberArrayData->Type is not (SlotType.Action or SlotType.CraftAction)) {
            ApplyColoring(hotBarSlotData, false, false);
            return;
        }

        if (config.ApplyToSyncActions) {
            var action = GetAction(numberArrayData->ActionId);

            var actionLevel = action?.ClassJobLevel ?? 0;
            var playerLevel = IObjectTable.Get().LocalPlayer?.Level ?? 0;

            switch (action) {
                case null:
                    ApplyColoring(hotBarSlotData, false, false);
                    break;

                case { IsRoleAction: false } when actionLevel > playerLevel:
                    ApplyColoring(hotBarSlotData, false, true);
                    break;

                default:
                    ApplyColoring(hotBarSlotData, false, false);
                    break;
            }
        }
        else {
            ApplyColoring(hotBarSlotData, !numberArrayData->InRange, ShouldFadeAction(numberArrayData));
        }
    }

    private unsafe Action? GetAction(uint actionId) {
        var adjustedActionId = ActionManager.Instance()->GetAdjustedActionId(actionId);

        if (actionCache?.TryGetValue(adjustedActionId, out var action) ?? false) return action;

        action = IDataManager.Get().GetExcelSheet<Action>().GetRowOrDefault(adjustedActionId);
        actionCache?.Add(adjustedActionId, action);
        return action;
    }

    private static unsafe bool ShouldFadeAction(ActionBarSlotNumberArray* numberArrayData)
        => !(numberArrayData->Executable && numberArrayData->Executable2);

    private unsafe void ApplyColoring(ActionBarSlot* hotBarSlotData, bool redden, bool fade) {
        if (config is null) return;
        if (hotBarSlotData is null) return;

        var icon = hotBarSlotData->ImageNode;
        var frame = hotBarSlotData->FrameNode;

        if (icon is null || frame is null) return;

        icon->Color.R = 0xFF;
        icon->Color.G = config.ReddenOutOfRange && redden ? (byte)(0xFF * ((100 - config.ReddenPercentage) / 100.0f)) : (byte)0xFF;
        icon->Color.B = config.ReddenOutOfRange && redden ? (byte)(0xFF * ((100 - config.ReddenPercentage) / 100.0f)) : (byte)0xFF;
        icon->Color.A = fade ? (byte)(0xFF * ((100 - config.FadePercentage) / 100.0f)) : (byte)0xFF;

        frame->Color.A = fade ? config.ApplyToFrame ? (byte)(0xFF * ((100 - config.FadePercentage) / 100.0f)) : (byte)0xFF : (byte)0xFF;
    }

    private static unsafe void ResetAllHotbars() {
        foreach (var addon in RaptureAtkUnitManager.Instance()->AllLoadedUnitsList.Entries) {
            if (addon.Value is null) continue;
            if (addon.Value->NameString.Contains("_Action") && !addon.Value->NameString.Contains("Contents")) {
                var actionBar = (AddonActionBarBase*)addon.Value;
                if (actionBar is null) continue;
                if (actionBar->ActionBarSlotVector.First is null) continue;

                foreach (var slot in actionBar->ActionBarSlotVector) {
                    if (slot.Icon is not null) {
                        var iconComponent = (AtkComponentIcon*)slot.Icon->Component;
                        if (iconComponent is null) continue;

                        iconComponent->IconImage->Color = Vector4.One.ToByteColor();
                        iconComponent->Frame->Color = Vector4.One.ToByteColor();
                    }
                }
            }
        }
    }
}
