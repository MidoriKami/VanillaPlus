using System.Linq;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using KamiToolKit.UI.Overlays.MapOverlay;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.ShowEnemies;

public class ShowEnemies : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_ShowEnemies,
        Description = Strings.ModificationDescription_ShowEnemies,
        ImageName = "ShowEnemies.png",
        Type = ModificationType.UserInterface,
        SubType = ModificationSubType.Map,
        Authors = ["MidoriKami"],
        CompatibilityModule = new QuestAwayCompatabilityModule(),
    };

    private MapOverlayController? mapOverlayController;

    public override async Task OnEnableAsync() {
        mapOverlayController = new MapOverlayController();

        await IFramework.Get().Run(() => {
            unsafe {
                foreach (var index in Enumerable.Range(0, CharacterManager.Instance()->BattleCharas.Length)) {
                    mapOverlayController.AddMarker(new EnemyMapMarker {
                        ObjectIndex = index,
                    });
                }
            }

            mapOverlayController.Enable();
        });
    }

    public override async Task OnDisableAsync() {
        await IFramework.Get().Run(() => mapOverlayController?.Dispose());
        mapOverlayController = null;
    }
}
