using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Services.Controllers;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.FadeLootButton;

public class FadeLootButton : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_FadeLootButton,
        Description = Strings.ModificationDescription_FadeLootButton,
        ImageName = "FadeLootButton.png",
        Type = ModificationType.UserInterface,
        Authors = ["MidoriKami"],
    };

    private AddonController? notificationLootController;
    private FadeLootButtonConfig? config;

    public override async Task OnEnableAsync() {
        config = await FadeLootButtonConfig.Load();

        unsafe {
            notificationLootController = new AddonController {
                AddonName = "_NotificationLoot",
                OnUpdate = UpdateNotificationLoot,
                OnFinalize = FinalizeNotificationLoot,
            };
        }

        await notificationLootController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await notificationLootController.DisposeAsyncSafe();
        notificationLootController = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.FadeLootButton_CategoryStyleSettings, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .Row(Strings.FadeLootButton_LabelFadePercentage, sliderBuilder => sliderBuilder
                .FloatSlider(config?.FadePercent ?? 0.5f, 0.0f, 1.0f, newValue => {
                    config?.FadePercent = newValue;
                    config?.Save();
                }, slider => slider.Step = 0.05f)));

    private unsafe void UpdateNotificationLoot(AtkUnitBase* addon) {
        if (config is null) return;
        if (addon->RootNode is null) return;

        if (AllLootRolled()) {
            addon->RootNode->Color.A = (byte)(255 * (1.0f - config.FadePercent));
        }
        else {
            addon->RootNode->Color.A = 255;
        }
    }

    private static unsafe void FinalizeNotificationLoot(AtkUnitBase* addon) {
        if (addon->RootNode is null) return;

        addon->RootNode->Color.A = 255;
    }

    private static unsafe bool AllLootRolled() {
        foreach (ref var lootItem in Loot.Instance()->Items) {
            if (lootItem is { ItemId: not 0, RollState: not RollState.Rolled }) {
                return false;
            }
        }

        return true;
    }
}
