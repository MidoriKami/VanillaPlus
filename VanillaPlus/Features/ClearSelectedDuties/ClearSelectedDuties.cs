using System.Threading.Tasks;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Enums;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using KamiToolKit.Controls.Builders;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.ClearSelectedDuties;

public class ClearSelectedDuties : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_ClearSelectedDuties,
        Description = Strings.ModificationDescription_ClearSelectedDuties,
        Authors = ["MidoriKami"],
        Type = ModificationType.GameBehavior,
    };

    private ClearSelectedDutiesConfig? config;

    public override async Task OnEnableAsync() {
        config = await ClearSelectedDutiesConfig.Load();

        IAddonLifecycle.Get().RegisterListener(AddonEvent.PostSetup, "ContentsFinder", OnContentsFinderSetup);
    }

    public override Task OnDisableAsync() {
        IAddonLifecycle.Get().UnregisterListener(OnContentsFinderSetup);

        config = null;

        return Task.CompletedTask;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.Settings, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .CheckboxRow(Strings.ClearSelectedDuties_DisableWhenUnrestricted, config?.DisableWhenUnrestricted ?? true, newValue => {
                config?.DisableWhenUnrestricted = newValue;
                config?.Save();
            }));

    private unsafe void OnContentsFinderSetup(AddonEvent type, AddonArgs args) {
        if (config is null) return;

        var contentsFinder = ContentsFinder.Instance();
        var agent = AgentContentsFinder.Instance();
        var addon = args.GetAddon<AddonContentsFinder>();

        if (contentsFinder->QueueInfo.QueueState is not ContentsFinderQueueState.None)
            return;

        if (!IsRouletteTab(addon) && config.DisableWhenUnrestricted && contentsFinder->IsUnrestrictedParty) return;

        agent->AgentInterface.SendCommand(0, [12, 1]);
    }

    private static unsafe bool IsRouletteTab(AddonContentsFinder* addon)
        => addon->SelectedRadioButton is 0;
}
