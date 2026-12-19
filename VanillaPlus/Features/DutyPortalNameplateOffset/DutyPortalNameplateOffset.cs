using System.Collections.Generic;
using System.Threading.Tasks;
using Dalamud.Game.Gui.NamePlate;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Lumina.Excel.Sheets;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using DalamudObjectKind = Dalamud.Game.ClientState.Objects.Enums.ObjectKind;

namespace VanillaPlus.Features.DutyPortalNameplateOffset;

public class DutyPortalNameplateOffset : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_DutyPortalNameplateOffset,
        Description = Strings.ModificationDescription_DutyPortalNameplateOffset,
        ImageName = "DutyPortalNameplateOffset.png",
        Type = ModificationType.UserInterface,
        Authors = ["Epinephren"],
    };

    // Slightly below SE's current elevated raid nameplate height.
    private const float RaisedNameplateY = 3.1f;

    public override Task OnEnableAsync() {
        INamePlateGui.Get().OnDataUpdate += OnNamePlateUpdate;

        return Task.CompletedTask;
    }

    public override Task OnDisableAsync() {
        INamePlateGui.Get().OnDataUpdate -= OnNamePlateUpdate;

        return Task.CompletedTask;
    }

    private static unsafe void OnNamePlateUpdate(INamePlateUpdateContext context, IReadOnlyList<INamePlateUpdateHandler> handlers) {
        foreach (var handler in handlers) {

            if (handler.GameObject is not { Address: not 0, ObjectKind: DalamudObjectKind.EventObj } handlerGameObject) continue;
            if (!handlerGameObject.IsValid()) continue;

            var nativeObject = (EventObject*)handlerGameObject.Address;
            if (nativeObject->EventHandler is null) continue;

            var eventHandler = nativeObject->EventHandler->GetEventId();

            if (eventHandler.ContentId is not EventHandlerContent.GimmickAccessor) continue;
            if (!IDataManager.Get().GetExcelSheet<GimmickAccessor>().TryGetRow(eventHandler, out var gimmickAccessor)) continue;

            // Type 5 = Duty Exists
            // Type 6 = Shortcuts
            if (gimmickAccessor.Type is not (5 or 6)) continue;

            if (nativeObject->NameplateOffset.Y < RaisedNameplateY) {
                nativeObject->NameplateOffset.Y = RaisedNameplateY;
                nativeObject->NameplateOffsetTarget.Y = RaisedNameplateY;
            }
        }
    }
}
