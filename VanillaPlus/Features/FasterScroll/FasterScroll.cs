using System;
using System.Threading.Tasks;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.FasterScroll;

public class FasterScroll : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_FasterScroll,
        Description = Strings.ModificationDescription_FasterScroll,
        Authors = ["MidoriKami"],
        Type = ModificationType.GameBehavior,
    };

    private Hook<AtkComponentScrollBar.Delegates.ReceiveEvent>? scrollBarReceiveEventHook;

    private FasterScrollConfig? config;

    public override async Task OnEnableAsync() {
        config = await FasterScrollConfig.Load();

        config.SpeedMultiplier = MathF.Round(config.SpeedMultiplier, 1);

        unsafe {
            scrollBarReceiveEventHook = IGameInteropProvider.Get()
                .HookFromAddress<AtkComponentScrollBar.Delegates.ReceiveEvent>(
                    AtkComponentScrollBar.StaticVirtualTablePointer->ReceiveEvent,
                    AtkComponentScrollBarReceiveEvent
                );
        }

        await scrollBarReceiveEventHook.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await scrollBarReceiveEventHook.DisposeAsync();
        scrollBarReceiveEventHook = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.Settings, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .Row(Strings.FasterScroll_LabelSpeedMultiplier, sliderBuilder => sliderBuilder
                .FloatSlider(config?.SpeedMultiplier ?? 3.0f, 0.5f, 4.0f, newValue => {
                    config?.SpeedMultiplier = newValue;
                    config?.Save();
                }, slider => slider.Step = 0.1f)));

    private unsafe void AtkComponentScrollBarReceiveEvent(AtkComponentScrollBar* thisPtr, AtkEventType type, int param, AtkEvent* eventPointer, AtkEventData* dataPointer) {
        try {
            if (config is null) {
                scrollBarReceiveEventHook!.Original(thisPtr, type, param, eventPointer, dataPointer);
                return;
            }

            thisPtr->MouseWheelSpeed = (short)(config.SpeedMultiplier * thisPtr->MouseWheelSpeed);
            scrollBarReceiveEventHook!.Original(thisPtr, type, param, eventPointer, dataPointer);
            thisPtr->MouseWheelSpeed = (short)(thisPtr->MouseWheelSpeed / config.SpeedMultiplier);
        }
        catch (Exception e) {
            IPluginLog.Get().Exception(e);
        }
    }
}
