using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Services.Controllers;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.BetterSelectString;

public class BetterSelectString : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_BetterSelectString,
        Description = Strings.ModificationDescription_BetterSelectString,
        ImageName = "BetterSelectString.png",
        Type = ModificationType.UserInterface,
        Authors = ["MidoriKami"],
    };

    private AddonController<AddonSelectString>? selectStringController;
    private NativeListController<AddonSelectString>? selectStringListController;

    public override async Task OnEnableAsync() {
        unsafe {
            selectStringController = new AddonController<AddonSelectString> {
                AddonName = "SelectString",
                OnPostSetup = addon => addon->AtkUnitBase.Size += new Vector2(32.0f, 0.0f),
                OnPostUpdate = UpdateSelectString,
                OnFinalize = addon => addon->AtkUnitBase.Size -= new Vector2(32.0f, 0.0f),
            };
        }

        await selectStringController.EnableAsync();

        unsafe {
            selectStringListController = new NativeListController<AddonSelectString> {
                AddonName = "SelectString",
                GetPopulatorNode = addon => addon->GetComponentListById(3)->GetComponentItemRendererById(5),
                UpdateElement = (_, item) => {
                    var textNode = item.GetNode<AtkTextNode>(0);
                    if (textNode is null) return;
                    if (item.ItemIndex > 19) return;

                    var keyIndex = (item.ItemIndex + 1) % 10;
                    var keyLabel = item.ItemIndex >= 10 ? $"Shift+{keyIndex}. " : $"{keyIndex}. ";

                    using var stringBuilder = new RentedSeStringBuilder();
                    var builtString = stringBuilder
                        .Builder.Append(keyLabel)
                        .Append(textNode->GetText().AsReadOnlySeStringSpan())
                        .GetViewAsSpan();

                    textNode->SetText(builtString);
                },
            };
        }

        await selectStringListController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await selectStringListController.DisposeAsyncSafe();
        selectStringListController = null;

        await selectStringListController.DisposeAsyncSafe();
        selectStringController = null;
    }

    private static unsafe void UpdateSelectString(AddonSelectString* addon) {
        if (RaptureAtkModule.Instance()->IsTextInputActive()) return;

        var listComponent = addon->GetComponentListById(3);
        if (listComponent is null) return;

        // Doesn't need to have any actual data, just needs to exist so the game can set it as "handled"
        var atkEvent = stackalloc AtkEvent[1];
        var atkEventData = stackalloc AtkEventData[1];
        var isShiftPressed = IKeyState.Get().IsVirtualKeyValid(VirtualKey.SHIFT) && IKeyState.Get()[(int)VirtualKey.SHIFT];

        foreach (var index in Enumerable.Range(0, listComponent->ListLength)) {
            if (index >= 20) break;
            if (isShiftPressed != index >= 10) continue;

            var keyIndex = (index + 1) % 10;

            var topRowKey = VirtualKey.KEY_0 + (ushort)keyIndex;
            var isTopRowKeyPressed = IKeyState.Get().IsVirtualKeyValid(topRowKey) && IKeyState.Get()[(int)topRowKey];

            if (isTopRowKeyPressed) {
                IKeyState.Get()[(int)topRowKey] = false;

                atkEventData->ListItemData.SelectedIndex = index;
                addon->PopupMenu.ReceiveEvent(AtkEventType.ListItemClick, 0, atkEvent, atkEventData);
                return;
            }

            var numpadKey = VirtualKey.NUMPAD0 + (ushort)keyIndex;
            var isNumpadKeyPressed = IKeyState.Get().IsVirtualKeyValid(numpadKey) && IKeyState.Get()[(int)numpadKey];

            if (isNumpadKeyPressed) {
                IKeyState.Get()[(int)numpadKey] = false;

                atkEventData->ListItemData.SelectedIndex = index;
                addon->PopupMenu.ReceiveEvent(AtkEventType.ListItemClick, 0, atkEvent, atkEventData);
                return;
            }
        }
    }
}
