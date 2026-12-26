using System.Drawing;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using KamiToolKit.Controls.Builders;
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

    private BetterCursorConfig? config;
    private CursorImageNode? overlayNode;

    public override async Task OnEnableAsync() {
        config = await BetterCursorConfig.Load();

        await INativeOverlayProvider.Get().AddNodeAsync(() => overlayNode = new CursorImageNode { Config = config }, 12);
    }

    public override async Task OnDisableAsync() {
        await INativeOverlayProvider.Get().DisposeNodeAsync(overlayNode, 12);
        overlayNode = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.BetterCursor_CategoryStyle, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .ColorEditRow(Strings.Common_Color, config?.Color ?? Vector4.One, KnownColor.White, newValue => {
                config?.Color = newValue;
                config?.Save();
            })
            .FloatSliderRow(Strings.BetterCursor_LabelSize, config?.Size ?? 96.0f, 16.0f, 512.0f, newValue => {
                config?.Size = newValue;
                config?.Save();
            })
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
            .TextCentered(Strings.Common_Visibility, 18)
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
            .IconSelect(Strings.Common_Icon, config?.IconId ?? 60498, newValue => {
                config?.IconId = newValue;
                config?.Save();
            }));
}
