using System.Collections.Generic;
using System.Threading.Tasks;
using Dalamud.Game.Gui.NamePlate;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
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

            if (handler.GameObject is not { Address: not 0 } validGameObject) continue;

            var nativeObject = (GameObject*)validGameObject.Address;

            switch (handler) {

                // Shortcut Objects
                case { GameObject: { ObjectKind: DalamudObjectKind.EventObj, BaseId: 0x1E8F74 } }:

                // Exit Objects
                case { GameObject: { ObjectKind: DalamudObjectKind.EventObj, BaseId: 0x1E850B } }:

                // Exit Objects
                case { GameObject: { ObjectKind: DalamudObjectKind.EventObj, EntityId: not 0xE0000000 } }
                    when nativeObject->EventId is { Id: not 0, EntryId: not 60006 }:

                    if (nativeObject->NameplateOffset.Y < RaisedNameplateY) {
                        nativeObject->NameplateOffset.Y = RaisedNameplateY;
                        nativeObject->NameplateOffsetTarget.Y = RaisedNameplateY;
                    }

                    break;
            }
        }
    }
}
