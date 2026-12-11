using System;
using System.Linq;
using System.Threading.Tasks;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI.Nodes.Layout;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.HideUnwantedBanners;

public class HideUnwantedBanners : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_HideUnwantedBanners,
        Description = Strings.ModificationDescription_HideUnwantedBanners,
        Authors = ["MidoriKami"],
        Type = ModificationType.GameBehavior,
        CompatibilityModule = new SimpleTweaksCompatibilityModule("UiAdjustments@HideUnwantedBanner"),
    };

    private Hook<AddonImage.Delegates.SetImage>? setImageTextureHook;

    private HideUnwantedBannersConfig? config;
    private ListNode<BannerConfig, BannerConfigListItemNode>? bannerListNode;

    public override async Task OnEnableAsync() {
        config = await HideUnwantedBannersConfig.Load();

        unsafe {
            setImageTextureHook = IGameInteropProvider.Get().HookFromAddress<AddonImage.Delegates.SetImage>(
                AddonImage.Addresses.SetImage.Value,
                OnSetImageTexture
            );
        }

        await setImageTextureHook.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await setImageTextureHook.DisposeAsync();
        setImageTextureHook = null;

        config?.Save();
        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .List(config?.BannerSettings ?? [], OnListItemSelected, out bannerListNode, node => {
            node.NodeReferenceData = config;
        });

    public override void UpdateConfigUi()
        => bannerListNode?.Update();

    private void OnListItemSelected(BannerConfig item) {
        item.IsSuppressed = !item.IsSuppressed;
        config?.Save();

        bannerListNode?.OptionNodes.FirstOrDefault(node => node.ItemData == item)?.IsHovered = true;
        bannerListNode?.ClearSelection();
    }

    private unsafe void OnSetImageTexture(AddonImage* addon, int bannerId, IconSubFolder language, int soundEffectId) {
        try {
            if (config is not null) {
                if (config.BannerSettings.All(entry => entry.BannerId != bannerId)) {
                    config.BannerSettings.Add(new BannerConfig {
                        BannerId = bannerId,
                        IsSuppressed = false,
                    });
                    config.Save();
                }
                else {
                    if (config.BannerSettings.FirstOrDefault(entry => entry.BannerId == bannerId) is { IsSuppressed: true }) {
                        bannerId = 0;
                        soundEffectId = 0;
                    }
                }
            }
        }
        catch (Exception e) {
            IPluginLog.Get().Exception(e);
        }

        setImageTextureHook!.Original(addon, bannerId, language, soundEffectId);
    }
}
