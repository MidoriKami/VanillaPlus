using System;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI;
using KamiToolKit.UI.Overlays.UiOverlay;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.ClockOverlay;

public class ClockOverlay : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ClockOverlay_Title,
        Description = Strings.ClockOverlay_Description,
        ImageName = "ClockOverlay.png",
        Type = ModificationType.NewOverlay,
        Authors = ["Zeffuro"],
    };

    private ClockOverlayConfig? config;
    private OverlayController? overlayController;

    public override async Task OnEnableAsync() {
        config = await ClockOverlayConfig.Load();

        await IFramework.Get().Run(() => {
            overlayController = new OverlayController();
            overlayController.AddNode(new ClockOverlayNode {
                Config = config,
                Size = new Vector2(150.0f, 30.0f),
                Position = config.Position,
                OnMoveComplete = thisNode => {
                    config.Position = thisNode.Position;
                    config.Save();
                },
            });
        });
    }

    public override async Task OnDisableAsync() {
        await IFramework.Get().Run(() => overlayController?.Dispose());
        overlayController = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.ClockOverlay_ClockSettings, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .CheckboxRow(Strings.ClockOverlay_ShowSeconds, config?.ShowSeconds ?? true, newValue => {
                config?.ShowSeconds = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.ClockOverlay_ShowSourcePrefix, config?.ShowPrefix ?? true, newValue => {
                config?.ShowPrefix = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.ClockOverlay_EnableMoving, config?.IsMoveable ?? false, newValue => {
                config?.IsMoveable = newValue;
                config?.Save();
            })
            .Row(Strings.ClockOverlay_TimeSource, comboBuilder => comboBuilder
                .Combo([.. Enum.GetValues<ClockType>().Distinct()], config?.Type ?? ClockType.Local, newValue => {
                    config?.Type = newValue;
                    config?.Save();
                }, value => value.Description))
            .TextCentered(Strings.ClockOverlay_CategoryVisualStyle, 18)
            .Spacer(10.0f)
            .Separator()
            .Spacer(6.0f)
            .Row(Strings.ClockOverlay_LabelTextColor, colorBuilder => colorBuilder
                .ColorEdit4(config?.TextColor ?? ColorHelper.GetColor(1), ColorHelper.GetColor(1), newValue => {
                    config?.TextColor = newValue;
                    config?.Save();
                }))
            .Row(Strings.ClockOverlay_LabelTextOutline, colorBuilder => colorBuilder
                .ColorEdit4(config?.TextOutlineColor ?? ColorHelper.GetColor(54), ColorHelper.GetColor(54), newValue => {
                    config?.TextOutlineColor = newValue;
                    config?.Save();
                }))
            .Row(Strings.ClockOverlay_LabelFontSize, sliderBuilder => sliderBuilder
                .IntSlider(config?.FontSize ?? 20, 8, 32, newValue => {
                    config?.FontSize = newValue;
                    config?.Save();
                }))
            .Row(Strings.ClockOverlay_LabelFont, comboBuilder => comboBuilder
                .Combo([.. Enum.GetValues<FontType>().Distinct()], config?.FontType ?? FontType.Axis, newValue => {
                    config?.FontType = newValue;
                    config?.Save();
                }, value => value.Description))
            .Row(Strings.ClockOverlay_LabelAlignment, comboBuilder => comboBuilder
                .Combo([.. Enum.GetValues<AlignmentType>().Distinct()], config?.AlignmentType ?? AlignmentType.Center, newValue => {
                    config?.AlignmentType = newValue;
                    config?.Save();
                }, value => value.Description))
            .Row(Strings.ClockOverlay_TextRendering, comboBuilder => comboBuilder
                .Combo([.. Enum.GetValues<TextFlags>().Distinct()], config?.TextFlags ?? TextFlags.Edge, newValue => {
                    config?.TextFlags = newValue;
                    config?.Save();
                }, value => value.Description)));
}
