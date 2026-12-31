using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Services.Controllers;
using KamiToolKit.UI.Nodes;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.BetterSelectString;

public class BetterSelectString : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_BetterSelectString,
        Description = Strings.ModificationDescription_BetterSelectString,
        Type = ModificationType.UserInterface,
        Authors = ["MidoriKami"],
    };

    private DynamicAddonController? selectStringController;

    private NativeListController? selectStringListController;
    private NativeListController? selectIconStringListController;

    public override async Task OnEnableAsync() {
        unsafe {
            selectStringController = new DynamicAddonController {
                AddonNames = [ "SelectString", "SelectIconString" ],
                OnPostSetup = OnSelectStringSetup,
                OnPostUpdate = UpdateSelectString,
                OnFinalize = OnSelectStringFinalize,
            };
        }

        await selectStringController.EnableAsync();

        unsafe {
            selectStringListController = new NativeListController {
                AddonName = "SelectString",
                GetPopulatorNode = GetListPopulator,
                UpdateElement = UpdateListElement,
            };
        }

        await selectStringListController.EnableAsync();

        unsafe {
            selectIconStringListController = new NativeListController {
                AddonName = "SelectIconString",
                GetPopulatorNode = GetListPopulator,
                UpdateElement = UpdateListElement,
            };
        }

        await selectIconStringListController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await selectStringListController.DisposeAsyncSafe();
        selectStringListController = null;

        await selectStringController.DisposeAsyncSafe();
        selectStringController = null;

        await selectIconStringListController.DisposeAsyncSafe();
        selectIconStringListController = null;
    }

    private static unsafe void OnSelectStringSetup(AtkUnitBase* addon)
        => addon->Size += new Vector2(32.0f, 0.0f);

    private static unsafe void OnSelectStringFinalize(AtkUnitBase* addon)
        => addon->Size -= new Vector2(32.0f, 0.0f);

    private static unsafe AtkComponentListItemRenderer* GetListPopulator(AtkUnitBase* addon)
        => addon->GetComponentListById(3)->GetComponentItemRendererById(5);

    private static unsafe void UpdateListElement(AtkUnitBase* _, ListItemData item) {
        var textNode = item.GetNode<AtkTextNode>(0);
        if (textNode is null) return;
        if (item.ItemIndex > 19) return;

        var keyIndex = (item.ItemIndex + 1) % 10;
        var keyLabel = item.ItemIndex >= 10 ? $"Shift+{keyIndex}. " : $"{keyIndex}. ";

        using var stringBuilder = new RentedSeStringBuilder();
        var builtString = stringBuilder.Builder.Append(keyLabel)
            .Append(textNode->GetText().AsReadOnlySeStringSpan())
            .GetViewAsSpan();

        textNode->SetText(builtString);
    }

    private static unsafe void UpdateSelectString(AtkUnitBase* addon) {
        if (RaptureAtkModule.Instance()->IsTextInputActive()) return;

        var listComponent = addon->GetComponentListById(3);
        if (listComponent is null) return;

        // Doesn't need to have any actual data, just needs to exist so the game can set it as "handled"
        var isShiftPressed = IKeyState.Get().IsVirtualKeyValid(VirtualKey.SHIFT) && IKeyState.Get()[(int)VirtualKey.SHIFT];

        foreach (var index in Enumerable.Range(0, listComponent->ListLength)) {
            if (index >= 20) break;
            if (isShiftPressed != index >= 10) continue;

            var keyIndex = (index + 1) % 10;

            var topRowKey = VirtualKey.KEY_0 + (ushort)keyIndex;
            var isTopRowKeyPressed = IKeyState.Get().IsVirtualKeyValid(topRowKey) && IKeyState.Get()[(int)topRowKey];

            if (isTopRowKeyPressed) {
                IKeyState.Get()[(int)topRowKey] = false;

                ActivateButton(addon, index);
                return;
            }

            var numpadKey = VirtualKey.NUMPAD0 + (ushort)keyIndex;
            var isNumpadKeyPressed = IKeyState.Get().IsVirtualKeyValid(numpadKey) && IKeyState.Get()[(int)numpadKey];

            if (isNumpadKeyPressed) {
                IKeyState.Get()[(int)numpadKey] = false;

                ActivateButton(addon, index);
                return;
            }
        }
    }

    private static unsafe void ActivateButton(AtkUnitBase* addon, int index) {
        var atkEvent = stackalloc AtkEvent[1];
        var atkEventData = stackalloc AtkEventData[1];

        atkEventData->ListItemData.SelectedIndex = index;

        switch (addon->NameString) {
            case "SelectString":
                var addonSelectString = (AddonSelectString*)addon;
                addonSelectString->PopupMenu.ReceiveEvent(AtkEventType.ListItemClick, 0, atkEvent, atkEventData);
                break;

            case "SelectIconString":
                var addonSelectIconString = (AddonSelectIconString*)addon;
                addonSelectIconString->PopupMenu.ReceiveEvent(AtkEventType.ListItemClick, 0, atkEvent, atkEventData);
                break;
        }
    }
}
