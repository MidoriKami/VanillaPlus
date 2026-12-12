using System.Collections.Generic;
using Dalamud.Game.Addon.Events;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace VanillaPlus.Extensions;

/// <summary>
/// Extensions for Dalamud's <see cref="IAddonLifecycle"/> service for triggering events for native window events.
/// </summary>
public static class AddonLifecycleExtensions {
    extension(IAddonLifecycle addonLifecycle) {

        /// <summary>
        /// Logs the specified event for all addons.
        /// </summary>
        public void LogAll(params AddonEvent[] addonEvents) {
            foreach (var addonEvent in addonEvents) {
                addonLifecycle.RegisterListener(addonEvent, string.Empty, LogEventMessage);
            }
        }

        /// <summary>
        /// Disables global logging for the specified events.
        /// </summary>
        public void UnlogAll(params AddonEvent[] addonEvents) {
            foreach (var addonEvent in addonEvents) {
                addonLifecycle.UnregisterListener(addonEvent, string.Empty, LogEventMessage);
            }
        }

        /// <summary>
        /// Logs the specified events for the specified addon. Logs a standard set of events if none provided.
        /// </summary>
        public void LogAddon(string addonName, params AddonEvent[] loggedEvents) {
            if (loggedEvents.Length is 0) {
                loggedEvents = [
                    AddonEvent.PreSetup,
                    AddonEvent.PreFinalize,
                    AddonEvent.PreRequestedUpdate,
                    AddonEvent.PreRefresh,
                    AddonEvent.PreReceiveEvent,
                    AddonEvent.PreOpen,
                    AddonEvent.PreClose,
                    AddonEvent.PreShow,
                    AddonEvent.PreHide,
                ];
            }

            ActiveLoggers.TryAdd(addonName, [.. loggedEvents]);
            foreach (var eventType in loggedEvents) {
                addonLifecycle.RegisterListener(eventType, addonName, LogEventMessage);
            }
        }

        /// <summary>
        /// Disables logging for the specified addon, only disables events from <see cref="LogAddon"/>
        /// </summary>
        public void UnLogAddon(string addonName) {
            if (!ActiveLoggers.TryGetValue(addonName, out var loggedModules)) return;

            foreach (var loggedModule in loggedModules) {
                addonLifecycle.UnregisterListener(loggedModule, addonName, LogEventMessage);
            }
        }
    }

    private static readonly Dictionary<string, List<AddonEvent>> ActiveLoggers = [];

    private static unsafe void LogEventMessage(AddonEvent type, AddonArgs args) {
        var logString = $"[{args.AddonName}] [{type}] ";

        switch (type) {
            case AddonEvent.PreSetup or AddonEvent.PostSetup when args is AddonSetupArgs setupArgs:
                logString += $"AtkValue Count: {setupArgs.AtkValueCount}";
                break;

            case AddonEvent.PreRefresh or AddonEvent.PostRefresh when args is AddonRefreshArgs refreshArgs:
                logString += $"AtkValue Count: {refreshArgs.AtkValueCount}";
                break;

            case AddonEvent.PreReceiveEvent or AddonEvent.PostReceiveEvent when args is AddonReceiveEventArgs receiveEventArgs:
                var atkEventType = (AtkEventType)receiveEventArgs.AtkEventType;
                logString = logString.TrimEnd();
                logString += $"\n    Event: {atkEventType}\n    Param: {receiveEventArgs.EventParam}";

                var eventData = FormatEventData(atkEventType, (AtkEventData*)receiveEventArgs.AtkEventData);
                if (eventData is not null) logString += $"\n    {eventData}";
                break;

            case AddonEvent.PreClose or AddonEvent.PostClose when args is AddonCloseArgs closeArgs:
                logString += $"Fire Close Callback: {closeArgs.FireCallback}";
                break;

            case AddonEvent.PreShow or AddonEvent.PostShow when args is AddonShowArgs showArgs:
                logString += $"Silence Open SFX: {showArgs.SilenceOpenSoundEffect}, UnsetShowHideFlags: 0x{showArgs.UnsetShowHideFlags:X}";
                break;

            case AddonEvent.PreHide or AddonEvent.PostHide when args is AddonHideArgs hideArgs:
                logString += $"Fire Hide Callback: {hideArgs.CallHideCallback}, SetShowHideFlags: 0x{hideArgs.SetShowHideFlags:X}";
                break;

            case AddonEvent.PreFocusChanged or AddonEvent.PostFocusChanged when args is AddonFocusChangedArgs focusChangedArgs:
                logString += $"Should Focus: {focusChangedArgs.ShouldFocus}";
                break;

            // RequestedUpdate doesn't have any logging relevant data
            case AddonEvent.PreRequestedUpdate or AddonEvent.PostRequestedUpdate when args is AddonRequestedUpdateArgs:

            // Standard Addon Events
            case AddonEvent.PreUpdate or AddonEvent.PostUpdate:
            case AddonEvent.PreDraw or AddonEvent.PostDraw:
            case AddonEvent.PreFinalize:
            case AddonEvent.PreOpen or AddonEvent.PostOpen:
            case AddonEvent.PreMove or AddonEvent.PostMove:
            case AddonEvent.PreMouseOver or AddonEvent.PostMouseOver:
            case AddonEvent.PreMouseOut or AddonEvent.PostMouseOut:
            case AddonEvent.PreFocus or AddonEvent.PostFocus:
                // Don't add any additional data
                break;
        }

        IPluginLog.Get().Info(logString.Trim());
    }

    private static unsafe string? FormatEventData(AtkEventType eventType, AtkEventData* eventData) {
        if (eventData is null) return "AtkEventData: <null>";

        return eventType switch {
            AtkEventType.MouseDown or AtkEventType.MouseUp or AtkEventType.MouseMove or AtkEventType.MouseOver or AtkEventType.MouseOut or
                AtkEventType.MouseWheel or AtkEventType.MouseClick or AtkEventType.MouseDoubleClick or AtkEventType.ButtonPress or
                AtkEventType.ButtonRelease or AtkEventType.ButtonClick or AtkEventType.IconTextRollOver or AtkEventType.IconTextRollOut or
                AtkEventType.IconTextClick or AtkEventType.WindowRollOver or AtkEventType.WindowRollOut =>
                $"Mouse:\n      Position: ({eventData->MouseData.PosX}, {eventData->MouseData.PosY})\n      Wheel: {eventData->MouseData.WheelDirection}\n      Button: {eventData->MouseData.ButtonId}\n      Modifiers: {eventData->MouseData.Modifier}",

            AtkEventType.InputReceived or AtkEventType.InputNavigation or AtkEventType.InputBaseInputReceived =>
                $"Input:\n      Id: {eventData->InputData.InputId}\n      State: {eventData->InputData.State}\n      Modifiers: {eventData->InputData.Modifier}",

            AtkEventType.RawInputData => $"Raw Input:\n      Data: {FormatPointer(eventData->RawInputData)}",

            AtkEventType.FocusStart or AtkEventType.FocusStop =>
                $"Focus:\n      Res Node: {FormatPointer(eventData->FocusData.ResNode)}\n      Collision Node: {FormatPointer(eventData->FocusData.CollisionNode)}\n      Param: {eventData->FocusData.FocusParam}",

            AtkEventType.ValueUpdate or AtkEventType.SliderValueUpdate or AtkEventType.SliderReleased =>
                $"Value:\n      Current: {eventData->ValueData.NewValue}\n      Previous: {eventData->ValueData.LastValue}",

            AtkEventType.ListButtonPress or AtkEventType.ListItemRollOver or AtkEventType.ListItemRollOut or AtkEventType.ListItemClick or
                AtkEventType.ListItemDoubleClick or AtkEventType.ListItemHighlight or AtkEventType.ListItemSelect or
                AtkEventType.ListItemPadDragDropBegin or AtkEventType.ListItemPadDragDropEnd or AtkEventType.ListItemPadDragDropInsert =>
                $"List Item:\n      Index: {eventData->ListItemData.SelectedIndex}\n      Hovered Index: {eventData->ListItemData.HoveredItemIndex3}\n      Button: {eventData->ListItemData.MouseButtonId}\n      Modifiers: {eventData->ListItemData.MouseModifier}",

            AtkEventType.DragDropBegin or AtkEventType.DragDropEnd or AtkEventType.DragDropInsertAttempt or AtkEventType.DragDropInsert or
                AtkEventType.DragDropCanAcceptCheck or AtkEventType.DragDropRollOver or AtkEventType.DragDropRollOut or
                AtkEventType.DragDropDiscard or AtkEventType.DragDropClick =>
                $"Drag Drop:\n      Component: {FormatPointer(eventData->DragDropData.ComponentNode)}\n      Button: {eventData->DragDropData.MouseButtonId}\n      Modifiers: {eventData->DragDropData.MouseModifier}",

            AtkEventType.ChildAddonAttached => $"Addon Control:\n      Unit Base: {FormatPointer(eventData->AddonControlData.UnitBase)}",
            AtkEventType.TimelineActiveLabelChanged => $"Timeline:\n      Label: {eventData->TimelineData.LabelId}\n      Jump Behavior: {eventData->TimelineData.JumpBehavior}",
            AtkEventType.LinkMouseClick or AtkEventType.LinkMouseOver or AtkEventType.LinkMouseOut => $"Link:\n      Data: {FormatPointer(eventData->LinkData)}",

            AtkEventType.Resize or AtkEventType.DialogueClose or AtkEventType.DialogueSubmit or AtkEventType.TimerTick or AtkEventType.TimerEnd or
                AtkEventType.TimerStart or AtkEventType.TweenProgress or AtkEventType.TweenComplete or AtkEventType.WindowChangeScale => null,

            _ => "AtkEventData: <unmapped>",
        };
    }

    private static unsafe string FormatPointer(void* pointer) => pointer is null ? "null" : $"0x{(nuint)pointer:X}";
}
