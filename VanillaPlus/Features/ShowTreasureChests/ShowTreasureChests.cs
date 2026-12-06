using System.Linq;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using KamiToolKit.UI.Overlays.MapOverlay;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.ShowTreasureChests;

public class ShowTreasureChests : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_ShowTreasureChests,
        Description = Strings.ModificationDescription_ShowTreasureChests,
        ImageName = "ShowTreasureChests.png",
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
                foreach (var index in Enumerable.Range(0, EventObjectManager.Instance()->EventObjects.Length)) {
                    mapOverlayController.AddMarker(new TreasureChestMapMarker {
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
