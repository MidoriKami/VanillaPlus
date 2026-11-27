using System;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Primitives.NativeAddon;
using VanillaPlus.Features.HideUnwantedBanners.Nodes;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Features.HideUnwantedBanners.Addons;

public class HideUnwantedBannersAddon(HideUnwantedBannersConfig config) : NativeAddon {
    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        base.OnSetup(addon, atkValueSpan);

        listNode = new ListNode<BannerConfig, BannerConfigListItemNode> {
            Position = ContentStartPosition,
            Size = ContentSize,
            Options = config.BannerSettings,
        };
        listNode.AttachNode(this);
    }

    protected override unsafe void OnUpdate(AtkUnitBase* addon) {
        base.OnUpdate(addon);

        listNode?.Update();
    }

    protected override unsafe void OnFinalize(AtkUnitBase* addon) {
        base.OnFinalize(addon);

        listNode = null;
        config.Save();
    }

    private ListNode<BannerConfig, BannerConfigListItemNode>? listNode;
}
