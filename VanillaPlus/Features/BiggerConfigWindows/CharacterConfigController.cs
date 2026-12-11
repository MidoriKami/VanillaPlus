using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Services.Controllers;

namespace VanillaPlus.Features.BiggerConfigWindows;

public class CharacterConfigController : IAsyncDisposable {
    public required BiggerConfigWindowsConfig Config { get; init; }

    private AddonController? characterConfigController;
    private DynamicAddonController? childAddonController;

    // Doesn't seem like there's a way around this, the parent addon doesn't appear to have a reference to its children.
    private readonly List<string> childAddons = [
        "ConfigCharaOpeGeneral", "ConfigCharaOpeTarget", "ConfigCharaOpeCircle", "ConfigCharaOpeChara",
        "ConfigCharaItem", "ConfigCharacterHudGeneral", "ConfigCharacterHudHud", "ConfigCharaNamePlateOthers", "ConfigCharaNamePlateNpc",
        "ConfigCharaNamePlateGen", "ConfigCharaHotbarDisplay", "ConfigCharaHotbarXHB", "ConfigCharaHotbarXHBCustom", "ConfigCharaChatLogGen",
        "ConfigCharaChatLogDetail", "ConfigCharaChatLogRing",
    ];

    public async Task EnableAsync() {
        unsafe {
            characterConfigController = new AddonController {
                AddonName = "ConfigCharacter",
                OnPostSetup = SetupConfigCharacter,
                OnFinalize = FinalizeConfigCharacter,
            };
        }

        await characterConfigController.EnableAsync();

        unsafe {
            childAddonController = new DynamicAddonController {
                AddonNames = childAddons,
                OnPostSetup = SetupConfigCharacterChild,
                OnFinalize = FinalizeConfigCharacterChild,
            };
        }

        await childAddonController.EnableAsync();
    }

    public async ValueTask DisposeAsync() {
        await childAddonController.DisposeAsyncSafe();
        childAddonController = null;

        await characterConfigController.DisposeAsyncSafe();
        characterConfigController = null;
    }

    private unsafe void SetupConfigCharacter(AtkUnitBase* addon) {
        if (AtkStage.Instance()->ScreenSize.Height < addon->Size.Y + Config.SystemConfigAdditionalHeight) {
            IChatGui.Get().PrintError(Strings.BiggerConfigWindows_ErrorHeightTooBig, "VanillaPlus");
            IPluginLog.Get().Warning("Unable to resize config window, height would be too big.", "BiggerConfigWindow");
            return;
        }

        addon->Size += new Vector2(0.0f, Config.CharacterConfigAdditionalHeight);

        // Adjust "Default" "Apply" "Close" container
        addon->GetNodeById(35)->Position += new Vector2(0.0f, Config.CharacterConfigAdditionalHeight);

        // Adjust vertical line ninegridnode
        addon->GetNodeById(34)->Size += new Vector2(0.0f, Config.CharacterConfigAdditionalHeight);
    }

    private unsafe void FinalizeConfigCharacter(AtkUnitBase* addon) {
        addon->Size -= new Vector2(0.0f, Config.CharacterConfigAdditionalHeight);

        // Adjust "Default" "Apply" "Close" container
        addon->GetNodeById(35)->Position -= new Vector2(0.0f, Config.CharacterConfigAdditionalHeight);

        // Adjust vertical line ninegridnode
        addon->GetNodeById(34)->Size -= new Vector2(0.0f, Config.CharacterConfigAdditionalHeight);
    }

    private unsafe void SetupConfigCharacterChild(AtkUnitBase* addon) {
        var scrollBarComponent = GetScrollbarForChild(addon);
        if (scrollBarComponent is null) return;

        scrollBarComponent->ResizeHeight(Config.CharacterConfigAdditionalHeight);

        // Adjust list area stop, only visible in certain themes
        addon->GetNodeById(5)->Position += new Vector2(0.0f, Config.CharacterConfigAdditionalHeight);

        ApplyStupidFixes(addon, true);
    }

    private unsafe void FinalizeConfigCharacterChild(AtkUnitBase* addon) {
        var scrollBarComponent = GetScrollbarForChild(addon);
        if (scrollBarComponent is null) return;

        scrollBarComponent->ResizeHeight(-Config.CharacterConfigAdditionalHeight);

        // Adjust list area stop, only visible in certain themes
        addon->GetNodeById(5)->Position -= new Vector2(0.0f, Config.CharacterConfigAdditionalHeight);

        ApplyStupidFixes(addon, false);
    }

    private static unsafe AtkComponentScrollBar* GetScrollbarForChild(AtkUnitBase* addon)
        => (AtkComponentScrollBar*)Marshal.ReadIntPtr((nint)addon, sizeof(AtkUnitBase));

    /// <summary>
    /// Applies manual adjustments to certain nodes because square has
    /// to be extra and do shit in a weird way.
    /// </summary>
    private unsafe void ApplyStupidFixes(AtkUnitBase* addon, bool isSetup) {
        switch (addon->NameString) {

            // The actual content node gets captured by mistake and moved.
            case "ConfigCharaChatLogRing":
                var realContentsNode = addon->GetNodeById(5);
                if (realContentsNode is not null) {
                    realContentsNode->Position = Vector2.Zero;
                }
                return;

            // Weird ass ninegrid line that's supposed to be below Display Name Presets gets moved by mistake.
            case "ConfigCharaNamePlateOthers" or "ConfigCharaNamePlateNpc":
                if (isSetup) {
                    addon->GetNodeById(5)->Position -= new Vector2(0.0f, Config.CharacterConfigAdditionalHeight);
                    addon->GetNodeById(9)->Visible = false;
                }
                else {
                    addon->GetNodeById(5)->Position += new Vector2(0.0f, Config.CharacterConfigAdditionalHeight);
                    addon->GetNodeById(9)->Visible = true;
                }
                break;
        }
    }
}
