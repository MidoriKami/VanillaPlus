using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.ZoneTransitionLabels;

public class ZoneTransitionLabels : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_ZoneTransitionLabels,
        Description = Strings.ModificationDescription_ZoneTransitionLabels,
        ImageName = "ZoneTransitionLabels/ZoneTransitionLabels.png",
        Type = ModificationType.NewOverlay,
        Authors = ["Abyeon"],
    };

    private ZoneWatcher? zoneWatcher;
    private ZoneLabelNode? overlayNode;

    public override async Task OnEnableAsync() {
        zoneWatcher = new ZoneWatcher();

        await INativeOverlayProvider.Get().AddNodeAsync(() => overlayNode = new ZoneLabelNode(zoneWatcher) { Size = new Vector2(300.0f, 30.0f) }, 0);
    }

    public override async Task OnDisableAsync() {
        await INativeOverlayProvider.Get().DisposeNodeAsync(overlayNode, 0);
        overlayNode = null;

        zoneWatcher?.Dispose();
        zoneWatcher = null;
    }
}
