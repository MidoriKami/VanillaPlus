using System;
using System.Linq;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI;
using Lumina.Text.ReadOnly;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.TargetCastBarCountdown;

public class TargetCastBarCountdown : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_TargetCastBarCountdown,
        Description = Strings.ModificationDescription_TargetCastBarCountdown,
        ImageName = "TargetCastBarCountdown.png",
        Authors = ["MidoriKami"],
        Type = ModificationType.UserInterface,
        CompatibilityModule = new SimpleTweaksCompatibilityModule("UiAdjustments@TargetCastbarCountdown"),
    };

    private PrimaryTargetCastbarController? primaryController;
    private PrimaryTargetAltCastbarController? primaryAltController;
    private FocusTargetCastbarController? focusController;
    private NameplateCastbarController? nameplateController;

    private TargetCastBarCountdownConfig? config;

    public override async Task OnEnableAsync() {
        config = await TargetCastBarCountdownConfig.Load();

        primaryController = new PrimaryTargetCastbarController(config);
        await primaryController.EnableAsync();

        primaryAltController = new PrimaryTargetAltCastbarController(config);
        await primaryAltController.EnableAsync();

        focusController = new FocusTargetCastbarController(config);
        await focusController.EnableAsync();

        nameplateController = new NameplateCastbarController();
        await nameplateController.EnableAsync();
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Scrolling(scrollBuilder => scrollBuilder
            .Spacer(10.0f)
            .TextCentered(Strings.Common_Toggles, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .CheckboxRow(Strings.TargetCastBarCountdown_CheckboxPrimary, config?.PrimaryTarget ?? true, newValue => {
                config?.PrimaryTarget = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.TargetCastBarCountdown_CheckboxFocus, config?.FocusTarget ?? false, newValue => {
                config?.FocusTarget = newValue;
                config?.Save();
            })
            .BuildAction(builder => BuildStyleConfig(builder, Strings.TargetCastBarCountdown_CategoryPrimaryStyle, primaryController?.LoadedStyle))
            .BuildAction(builder => BuildStyleConfig(builder, Strings.TargetCastBarCountdown_CategoryPrimaryAltStyle, primaryAltController?.LoadedStyle))
            .BuildAction(builder => BuildStyleConfig(builder, Strings.TargetCastBarCountdown_CategoryFocusStyle, focusController?.LoadedStyle))
            .BuildAction(builder => BuildStyleConfig(builder, Strings.TargetCastBarCountdown_CategoryNameplateStyle, nameplateController?.LoadedStyle)));

    private static void BuildStyleConfig(NodeBuilder nodeBuilder, ReadOnlySeString category, TextNodeStyle? style) {
        nodeBuilder
            .Spacer(10.0f)
            .TextCentered(category, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f);

        if (style is null) return;

        nodeBuilder
            .Row(Strings.NodeStyle_PositionLabel, positionBuilder => positionBuilder.RatioSplit([0.5f, 0.5f],
                configure: configure => configure.ShowSeparators = false,
                leftSplit => leftSplit.InputInt((int)style.Position.X, int.MinValue, int.MaxValue, newValue => {
                    style.Position = style.Position with { X = newValue };
                    SaveStyle(style);
                }),
                rightSplit => rightSplit.InputInt((int)style.Position.Y, int.MinValue, int.MaxValue, newValue => {
                    style.Position = style.Position with { Y = newValue };
                    SaveStyle(style);
                })))
            .ColorEditRow(Strings.TextNodeConfig_TextColor, style.TextColor, ColorHelper.GetColor(1), newValue => {
                style.TextColor = newValue;
                SaveStyle(style);
            })
            .ColorEditRow(Strings.TextNodeConfig_TextOutline, style.TextOutlineColor, ColorHelper.GetColor(23), newValue => {
                style.TextOutlineColor = newValue;
                SaveStyle(style);
            })
            .IntSliderRow(Strings.TextNodeConfig_FontSize, (int)style.FontSize, 8, 32, newValue => {
                style.FontSize = (uint)newValue;
                SaveStyle(style);
            })
            .ComboRow(Strings.TextNodeConfig_Font, [.. Enum.GetValues<FontType>().Distinct()], style.FontType, newValue => {
                style.FontType = newValue;
                SaveStyle(style);
            }, value => value.Description);
    }

    private static void SaveStyle(TextNodeStyle style)
        => style.StyleChanged?.Invoke(style);

    public override async Task OnDisableAsync() {
        await primaryController.DisposeAsyncSafe();
        primaryController = null;

        await primaryAltController.DisposeAsyncSafe();
        primaryAltController = null;

        await focusController.DisposeAsyncSafe();
        focusController = null;

        await nameplateController.DisposeAsyncSafe();
        nameplateController = null;

        config = null;
    }
}
