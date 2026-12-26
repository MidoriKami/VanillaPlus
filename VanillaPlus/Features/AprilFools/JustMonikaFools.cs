using System;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Primitives;
using VanillaPlus.Utilities;
using KamiToolKit.UI.Nodes;

namespace VanillaPlus.Features.AprilFools;

/// <summary>
/// Displays a window with a picture of Monika from Doki Doki Literature Club.
/// The window will reappear on each login and can simply be dismissed at any time.
/// </summary>
public class JustMonikaFools : FoolsModule {
    private class MonikaAddon : NativeAddon {
        private readonly string? imagePath;

        public MonikaAddon(string? imagePath) {
            this.imagePath = imagePath;
        }

        protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
            base.OnSetup(addon, atkValueSpan);

            if (imagePath is null) return;

            new ImGuiImageNode {
                Position = ContentStartPosition,
                Size = ContentSize,
                TexturePath = imagePath,
                FitTexture = true,
            }.AttachNode(this);
        }
    }

    private MonikaAddon? monikaAddon;

    public override bool IsEnabledByConfig
        => Config.JustMonika;

    protected override async Task OnEnable() {
        string? imagePath;
        try {
            imagePath = await RemoteImageAssetManager.GetRuntimeImagePathAsync(nameof(AprilFools), "justmonika.png");
        }
        catch (Exception exception) {
            IPluginLog.Get().Warning(exception, "Unable to prepare the Just Monika image.");
            imagePath = null;
        }

        monikaAddon = new MonikaAddon(imagePath) {
            InternalName = "JustMonika",
            Title = "Just Monika",
            Size = new Vector2(650.0f, 350.0f),
        };

        IClientState.Get().TerritoryChanged += OnTerritoryChanged;
    }

    protected override async Task OnDisable() {
        IClientState.Get().TerritoryChanged -= OnTerritoryChanged;

        await monikaAddon.DisposeAsyncSafe();
        monikaAddon = null;
    }

    private void OnTerritoryChanged(uint u)
        => monikaAddon?.Open();
}
