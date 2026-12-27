using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Services.Controllers;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.CommandPanelAdjustments;

public class CommandPanelAdjustments : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.QuickPanelAdjustments_DisplayName,
        Description = Strings.QuickPanelAdjustments_Description,
        ImageName = "QuickPanelAdjustments.png",
        Type = ModificationType.UserInterface,
        Authors = ["Pixis Lepus"],
    };

    private AddonController? quickPanelController;
    private QuickPanelAdjustmentsConfig? config;

    public override async Task OnEnableAsync() {
        config = await QuickPanelAdjustmentsConfig.Load();

        unsafe {
            quickPanelController = new AddonController {
                AddonName = "QuickPanel",
                OnPostUpdate = UpdateQuickPanel,
                OnPostRefresh = UpdateQuickPanel,
                OnPostRequestedUpdate = UpdateQuickPanel,
            };
        }

        await quickPanelController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await quickPanelController.DisposeAsyncSafe();
        quickPanelController = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.Common_Settings, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .CheckboxRow(Strings.QuickPanelAdjustments_LabelHideHighlighting, config?.HideHighlighting ?? true, newValue => {
                config?.HideHighlighting = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.QuickPanelAdjustments_LabelHideFocusBorder, config?.HideFocusBorder ?? true, newValue => {
                config?.HideFocusBorder = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.QuickPanelAdjustments_LabelHidePanelBackground, config?.HidePanelBackground ?? false, newValue => {
                config?.HidePanelBackground = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.QuickPanelAdjustments_LabelHideEmptySlots, config?.HideEmptySlots ?? false, newValue => {
                config?.HideEmptySlots = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.QuickPanelAdjustments_LabelMoveButtons, config?.MoveButtons ?? false, newValue => {
                config?.MoveButtons = newValue;
                config?.Save();
            })
            .ColorEditRow(Strings.QuickPanelAdjustments_BackgroundColor, config?.BackgroundColor ?? new Vector4(1.0f, 1.0f, 1.0f, 25.0f / 255.0f), new Vector4(1.0f, 1.0f, 1.0f, 25.0f / 255.0f), newValue => {
                config?.BackgroundColor = newValue;
                config?.Save();
            }));

    private unsafe void UpdateQuickPanel(AtkUnitBase* addon) {
        if (config is null) return;

        var windowComponent = addon->GetComponentById<AtkComponentWindow>(45);
        if (windowComponent is null) return;

        var highlightNode = windowComponent->GetNodeById(10);
        if (highlightNode is not null) {
            highlightNode->ToggleVisibility(!config.HideHighlighting);
        }

        var focusBorderNode = windowComponent->GetNodeById(8);
        if (focusBorderNode is not null) {
            focusBorderNode->ToggleVisibility(addon->IsFocused && !config.HideFocusBorder);
        }

        var backgroundNode = windowComponent->GetNodeById(9);
        if (backgroundNode is not null) {
            backgroundNode->ToggleVisibility(!config.HidePanelBackground);
            backgroundNode->AddColor = Vector3.Zero;
            backgroundNode->ColorVector = config.BackgroundColor;
        }

        var panelBackgroundNode = addon->GetNodeById(44);
        if (panelBackgroundNode is not null) {
            panelBackgroundNode->ToggleVisibility(!config.HidePanelBackground);
        }

        foreach (uint index in Enumerable.Range(19, 25)) {
            var componentDragDrop = addon->GetComponentById<AtkComponentDragDrop>(index);
            if (componentDragDrop is null) continue;

            var iconComponentNode = componentDragDrop->GetNodeById(2);
            if (iconComponentNode is null) continue;

            var slotFrameNode = componentDragDrop->GetNodeById(3);
            if (slotFrameNode is null) continue;

            slotFrameNode->ToggleVisibility(!config.HideEmptySlots && !iconComponentNode->IsVisible());
        }

        var closeButtonNode = windowComponent->GetNodeById(6);
        var settingsButtonNode = addon->GetNodeById(2);

        if (closeButtonNode is not null && settingsButtonNode is not null) {
            if (config.MoveButtons) {
                closeButtonNode->Position = new Vector2(234.0f, 37.0f);
                settingsButtonNode->Position = new Vector2(206.0f, 32.0f);
            }
            else {
                closeButtonNode->Position = new Vector2(258.0f, 10.0f);
                settingsButtonNode->Position = new Vector2(232.0f, 6.0f);
            }
        }
    }
}
