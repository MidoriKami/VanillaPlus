using System.Threading.Tasks;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.DisableAethernetCentering;

public class DisableAethernetCentering : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = "Disable Aethernet Centering",
        Description = "Prevents the map from opening centered on the player when using aethernets.",
        Type = ModificationType.GameBehavior,
        Authors = ["MidoriKami"],
    };

    private Hook<Atk2DAreaMap.Delegates.SetPosition>? setPositionHook;

    public override async Task OnEnableAsync() {
        unsafe {
            setPositionHook = IGameInteropProvider.Get()
                .HookFromAddress<Atk2DAreaMap.Delegates.SetPosition>(
                    Atk2DAreaMap.MemberFunctionPointers.SetPosition,
                    (_, _, _) => { }
                );
        }

        await setPositionHook.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await setPositionHook.DisposeAsync();
        setPositionHook = null;
    }
}
