using System.Drawing;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI.Overlays.UiOverlay;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.BetterCursor;

public class BetterCursor : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_BetterCursor,
        Description = Strings.ModificationDescription_BetterCursor,
        ImageName = "BetterCursor.png",
        Authors = ["MidoriKami"],
        Type = ModificationType.UserInterface,
    };

    private OverlayController? overlayController;
    private BetterCursorConfig? config;

    public override async Task OnEnableAsync() {
        config = await BetterCursorConfig.Load();

        await IFramework.Get().Run(() => {
            overlayController = new OverlayController();
            overlayController.AddNode(new CursorImageNode {
                Config = config,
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
            .TextCentered(Strings.BetterCursor_CategoryStyle, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .Row(Strings.Color, colorBuilder => colorBuilder
                .ColorEdit4(config?.Color ?? Vector4.One, KnownColor.White, newValue => {
                    config?.Color = newValue;
                    config?.Save();
                }))
            .Row(Strings.BetterCursor_LabelSize, sizeBuilder => sizeBuilder
                .FloatSlider(config?.Size ?? 96.0f, 16.0f, 512.0f, newValue => {
                    config?.Size = newValue;
                    config?.Save();
                }))
            .Spacer(10.0f)
            .TextCentered(Strings.BetterCursor_CategoryFunctions, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .CheckboxRow(Strings.BetterCursor_EnableAnimation, config?.Animations ?? false, newValue => {
                config?.Animations = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.BetterCursor_HideOnCameraMove, config?.HideOnCameraMove ?? false, newValue => {
                config?.HideOnCameraMove = newValue;
                config?.Save();
            })
            .Spacer(10.0f)
            .TextCentered(Strings.Visibility, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .CheckboxRow(Strings.BetterCursor_OnlyShowInCombat, config?.OnlyShowInCombat ?? false, newValue => {
                config?.OnlyShowInCombat = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.BetterCursor_OnlyShowInDuties, config?.OnlyShowInDuties ?? false, newValue => {
                config?.OnlyShowInDuties = newValue;
                config?.Save();
            })
            .Spacer(10.0f)
            .TextCentered(Strings.BetterCursor_CategoryIconSelection, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .IconSelect(Strings.Icon, config?.IconId ?? 60498, newValue => {
                config?.IconId = newValue;
                config?.Save();
            }));
}
