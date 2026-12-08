using System;
using System.Linq;
using System.Threading.Tasks;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.Text;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using KamiToolKit.Controls.Builders;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.LogSubtitles;

public class LogSubtitles : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_LogSubtitles,
        Description = Strings.ModificationDescription_LogSubtitles,
        ImageName = "LogSubtitles.png",
        Type = ModificationType.GameBehavior,
        Authors = ["beerpsi"],
    };

    private LogSubtitlesConfig? config;

    public override async Task OnEnableAsync() {
        config = await LogSubtitlesConfig.Load();

        // A TalkSubtitle addon is configured when entering a cutscene, and then refreshed when the first text line
        // is displayed. This addon is then teared down. Additional subtitle lines get a new TalkSubtitle addon.
        IAddonLifecycle.Get().RegisterListener(AddonEvent.PostSetup, "TalkSubtitle", OnAddonTalkSubtitleEvent);
        IAddonLifecycle.Get().RegisterListener(AddonEvent.PostRefresh, "TalkSubtitle", OnAddonTalkSubtitleEvent);
    }

    public override Task OnDisableAsync() {
        IAddonLifecycle.Get().UnregisterListener(OnAddonTalkSubtitleEvent);

        config = null;
        return Task.CompletedTask;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.LogSubtitles_CategoryGeneral, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .ComboRow(Strings.LogSubtitles_OutputChannel, [.. Enum.GetValues<XivChatType>().Distinct()], config?.Channel ?? XivChatType.NPCDialogueAnnouncements, newValue => {
                config?.Channel = newValue;
                config?.Save();
            }, value => value.Description));

    private unsafe void OnAddonTalkSubtitleEvent(AddonEvent evt, AddonArgs args) {
        var addon = args.GetAddon<AddonTalkSubtitle>();
        var subtitleText = addon->SubtitleText.AsReadOnlySeStringSpan();

        if (subtitleText.IsEmpty) return;
        if (addon->IsShowSuppressed) return;

        IChatGui.Get().Print(new XivChatEntry {
            Message = subtitleText.ToDalamudString(),
            Name = Strings.LogSubtitles_Narrator,
            Type = config?.Channel ?? XivChatType.NPCDialogueAnnouncements,
        });
    }
}
