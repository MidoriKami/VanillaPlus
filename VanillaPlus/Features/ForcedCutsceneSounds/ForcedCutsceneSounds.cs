using System;
using System.Collections.Generic;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using KamiToolKit.Controls.Builders;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using Task = System.Threading.Tasks.Task;

namespace VanillaPlus.Features.ForcedCutsceneSounds;

public class ForcedCutsceneSounds : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_ForcedCutsceneSounds,
        Description = Strings.ModificationDescription_ForcedCutsceneSounds,
        Authors = ["Haselnussbomber", "MidoriKami"],
        Type = ModificationType.GameBehavior,
        CompatibilityModule = new HaselTweaksCompatibilityModule("ForcedCutsceneMusic"),
    };

    private static readonly string[] ConfigOptions = [
        "IsSndMaster",
        "IsSndBgm",
        "IsSndSe",
        "IsSndVoice",
        "IsSndEnv",
        "IsSndSystem",
        "IsSndPerform",
    ];

    private Dictionary<string, bool>? wasMuted;

    private ForcedCutsceneSoundsConfig? config;
    private bool isRestoringSound;
    private bool? titleMasterMuteState;

    private Hook<EventSceneModuleTaskManager.Delegates.AddTask>? addTaskHook;

    public override async Task OnEnableAsync() {
        wasMuted = [];
        config = await ForcedCutsceneSoundsConfig.Load();

        unsafe {
            addTaskHook = IGameInteropProvider.Get().HookFromAddress<EventSceneModuleTaskManager.Delegates.AddTask>(
                EventSceneModuleTaskManager.Addresses.AddTask.Value,
                OnTaskAdded
            );
        }

        await addTaskHook.EnableAsync();

        IClientState.Get().Login += OnLogin;
        IClientState.Get().Logout += OnLogout;

        if (!IClientState.Get().IsLoggedIn && config.MuteOnTitle) {
            MuteTitleScreenAudio();
        }
    }

    public override async Task OnDisableAsync() {
        RestoreTitleScreenAudio();

        IClientState.Get().Login -= OnLogin;
        IClientState.Get().Logout -= OnLogout;

        await addTaskHook.DisposeAsync();
        addTaskHook = null;

        config = null;
        wasMuted = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.ForcedCutsceneSounds_CategoryGeneral, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .CheckboxRow(Strings.ForcedCutsceneSounds_RestoreMuteState, config?.Restore ?? true, newValue => {
                config?.Restore = newValue;
                config?.Save();
            })
            .Spacer(10.0f)
            .TextCentered(Strings.Common_Toggles, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .CheckboxRow(Strings.ForcedCutsceneSounds_UnmuteMaster, config?.HandleMaster ?? true, newValue => {
                config?.HandleMaster = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.ForcedCutsceneSounds_UnmuteBgm, config?.HandleBgm ?? true, newValue => {
                config?.HandleBgm = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.ForcedCutsceneSounds_UnmuteSe, config?.HandleSe ?? true, newValue => {
                config?.HandleSe = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.ForcedCutsceneSounds_UnmuteVoice, config?.HandleVoice ?? true, newValue => {
                config?.HandleVoice = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.ForcedCutsceneSounds_UnmuteEnv, config?.HandleEnv ?? true, newValue => {
                config?.HandleEnv = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.ForcedCutsceneSounds_UnmuteSystem, config?.HandleSystem ?? false, newValue => {
                config?.HandleSystem = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.ForcedCutsceneSounds_UnmutePerform, config?.HandlePerform ?? false, newValue => {
                config?.HandlePerform = newValue;
                config?.Save();
            })
            .Spacer(10.0f)
            .TextCentered(Strings.ForcedCutsceneSounds_CategorySpecial, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .CheckboxRow(Strings.ForcedCutsceneSounds_DisableMsq, config?.DisableInMsqRoulette ?? true, newValue => {
                config?.DisableInMsqRoulette = newValue;
                config?.Save();
            })
            .CheckboxRow(Strings.ForcedCutsceneSounds_MuteOnTitle, config?.MuteOnTitle ?? false, newValue => {
                config?.MuteOnTitle = newValue;
                config?.Save();

                if (newValue && !IClientState.Get().IsLoggedIn) {
                    MuteTitleScreenAudio();
                }
                else {
                    RestoreTitleScreenAudio();
                }
            }));

    private async void OnLogin() {
        try {
            await IFramework.Get().RunOnTick(RestoreTitleScreenAudio, delayTicks: 1);
        }
        catch (Exception e) {
            IPluginLog.Get().Exception(e);
        }
    }

    private async void OnLogout(int type, int code) {
        try {
            await IFramework.Get().RunOnTick(() => {
                if (config?.MuteOnTitle == true && !IClientState.Get().IsLoggedIn) {
                    MuteTitleScreenAudio();
                }
            }, delayTicks: 1);
        }
        catch (Exception e) {
            IPluginLog.Get().Exception(e);
        }
    }

    private void MuteTitleScreenAudio() {
        if (titleMasterMuteState.HasValue) return;

        var systemConfig = IGameConfig.Get().System;
        if (!systemConfig.TryGet("IsSndMaster", out bool wasMasterMuted)) return;

        titleMasterMuteState = wasMasterMuted;
        systemConfig.Set("IsSndMaster", true);
    }

    private void RestoreTitleScreenAudio() {
        if (titleMasterMuteState is not { } wasMasterMuted) return;

        titleMasterMuteState = null;
        IGameConfig.Get().System.Set("IsSndMaster", wasMasterMuted);
    }

    private unsafe void OnTaskAdded(EventSceneModuleTaskManager* thisPtr, EventSceneTaskInterface* task) {
        try
        {
            addTaskHook!.Original(thisPtr, task);
            IPluginLog.Get().Verbose($"SceneTaskAdded, Type: {task->Type} with flags {task->Flags}");

            if (config is null) return;
            if (config.DisableInMsqRoulette && AgentContentsFinder.Instance()->SelectedDuty is { ContentType: ContentsType.Roulette, Id: 3 }) return;

            switch (task->Type) {
                case EventSceneTaskType.PrepareCutScene:
                    UnmuteSoundSettings();
                    break;

                case EventSceneTaskType.PostCutScene when config.Restore:
                    isRestoringSound = true;
                    break;

                case EventSceneTaskType.FinalizeScene when isRestoringSound:
                    isRestoringSound = false;
                    RestoreSoundSettings();
                    break;
            }
        }
        catch (Exception e)
        {
            IPluginLog.Get().Exception(e);
        }
    }

    private void UnmuteSoundSettings() {
        if (wasMuted is null) return;

        foreach (var optionName in ConfigOptions) {
            var isMuted = IGameConfig.Get().System.TryGet(optionName, out bool value) && value;

            wasMuted[optionName] = isMuted;

            if (!ShouldHandle(optionName)) continue;
            if (!isMuted) continue;

            IGameConfig.Get().System.Set(optionName, false);
        }
    }

    private void RestoreSoundSettings() {
        if (wasMuted is null) return;

        foreach (var optionName in ConfigOptions) {
            if (!ShouldHandle(optionName)) continue;
            if (!wasMuted.TryGetValue(optionName, out var previousMuteValue)) continue;
            if (!previousMuteValue) continue;

            IGameConfig.Get().System.Set(optionName, previousMuteValue);
        }
    }

    private bool ShouldHandle(string optionName) {
        if (config is null) return false;

        return optionName switch {
            "IsSndMaster" => config.HandleMaster,
            "IsSndBgm" => config.HandleBgm,
            "IsSndSe" => config.HandleSe,
            "IsSndVoice" => config.HandleVoice,
            "IsSndEnv" => config.HandleEnv,
            "IsSndSystem" => config.HandleSystem,
            "IsSndPerform" => config.HandlePerform,
            _ => false,
        };
    }
}
