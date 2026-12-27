using System.Threading.Tasks;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.SuppressDialogueAdvance;

public class SuppressDialogueAdvance : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_SuppressDialogAdvance,
        Description = Strings.ModificationDescription_SuppressDialogAdvance,
        Type = ModificationType.GameBehavior,
        Authors = ["MidoriKami"],
    };

    private SuppressDialogAdvanceConfig? config;

    public override async Task OnEnableAsync() {
        config = await SuppressDialogAdvanceConfig.Load();

        IAddonLifecycle.Get().RegisterListener(AddonEvent.PreReceiveEvent, "Talk", OnTalkReceiveEvent);
    }

    public override Task OnDisableAsync() {
        IAddonLifecycle.Get().UnregisterListener(OnTalkReceiveEvent);

        config = null;

        return Task.CompletedTask;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .TextCentered(Strings.Common_Settings, 18)
        .Spacer(2.0f)
        .Separator()
        .Spacer(6.0f)
        .CheckboxRow(Strings.SuppressDialogAdvance_ApplyOnlyInCutscenes, config?.ApplyOnlyInCutscenes ?? true, newValue => {
            config?.ApplyOnlyInCutscenes = newValue;
            config?.Save();
        });

    private unsafe void OnTalkReceiveEvent(AddonEvent type, AddonArgs args) {
        if (args is not AddonReceiveEventArgs eventArgs) return;
        if ((config?.ApplyOnlyInCutscenes ?? false) && !ICondition.Get().IsInCutscene) return;

        if ((AtkEventType)eventArgs.AtkEventType is AtkEventType.MouseClick) {
            var addon = args.GetAddon<AddonTalk>();

            if (!addon->RootNode->CheckCollision(args.ClickPosition)) {
                eventArgs.AtkEventType = 0;
            }
        }
    }
}
