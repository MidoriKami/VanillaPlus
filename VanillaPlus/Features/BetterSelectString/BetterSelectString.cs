using System.Collections.Generic;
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

    private readonly HashSet<VirtualKey> trackedKeys = [
        VirtualKey.NUMPAD0, VirtualKey.NUMPAD1, VirtualKey.NUMPAD2, VirtualKey.NUMPAD3, VirtualKey.NUMPAD4,
        VirtualKey.NUMPAD5, VirtualKey.NUMPAD6, VirtualKey.NUMPAD7, VirtualKey.NUMPAD8, VirtualKey.NUMPAD9,
        VirtualKey.KEY_0, VirtualKey.KEY_1, VirtualKey.KEY_2, VirtualKey.KEY_3, VirtualKey.KEY_4,
        VirtualKey.KEY_5, VirtualKey.KEY_6, VirtualKey.KEY_7, VirtualKey.KEY_8, VirtualKey.KEY_9,
        VirtualKey.SHIFT,
    ];

    private bool isSelectStringActive;
    private readonly HashSet<VirtualKey> capturedInputs = [];

    public override async Task OnEnableAsync() {
        unsafe {
            selectStringController = new DynamicAddonController {
                AddonNames = [ "SelectString", "SelectIconString" ],
                OnPostSetup = OnSelectStringSetup,
                OnPreUpdate = UpdateSelectString,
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

        IFramework.Get().Update += OnFrameworkUpdate;
    }

    public override async Task OnDisableAsync() {
        IFramework.Get().Update -= OnFrameworkUpdate;

        await selectStringListController.DisposeAsyncSafe();
        selectStringListController = null;

        await selectStringController.DisposeAsyncSafe();
        selectStringController = null;

        await selectIconStringListController.DisposeAsyncSafe();
        selectIconStringListController = null;
    }

    private void OnFrameworkUpdate(IFramework framework) {
        if (!isSelectStringActive) return;

        capturedInputs.Clear();

        foreach (var trackedKey in trackedKeys) {
            if (IKeyState.Get().IsVirtualKeyValid(trackedKey)) {
                if (IKeyState.Get().GetRawValue(trackedKey) is not 0) {
                    capturedInputs.Add(trackedKey);
                }
            }
        }

        IKeyState.Get().ResetKeyCombo(capturedInputs);
    }

    private unsafe void OnSelectStringSetup(AtkUnitBase* addon) {
        addon->Size += new Vector2(32.0f, 0.0f);
        isSelectStringActive = true;
    }

    private unsafe void OnSelectStringFinalize(AtkUnitBase* addon) {
        addon->Size -= new Vector2(32.0f, 0.0f);
        isSelectStringActive = false;
    }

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

    private unsafe void UpdateSelectString(AtkUnitBase* addon) {
        if (RaptureAtkModule.Instance()->IsTextInputActive()) return;

        var listComponent = addon->GetComponentListById(3);
        if (listComponent is null) return;

        foreach (var index in Enumerable.Range(0, listComponent->ListLength)) {
            if (index >= 20) break;
            if (capturedInputs.Contains(VirtualKey.SHIFT) != index >= 10) continue;

            var keyIndex = (index + 1) % 10;

            var topRowKey = VirtualKey.KEY_0 + (ushort)keyIndex;
            if (capturedInputs.Contains(topRowKey)) {
                ActivateButton(addon, index);
                return;
            }

            var numpadKey = VirtualKey.NUMPAD0 + (ushort)keyIndex;
            if (capturedInputs.Contains(numpadKey)) {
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
