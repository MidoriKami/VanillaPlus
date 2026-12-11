using System;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Services.Controllers;
using VanillaPlus.Classes;
using VanillaPlus.Utilities;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI;

namespace VanillaPlus.Features.TargetCastBarCountdown;

public class PrimaryTargetAltCastbarController : IAsyncDisposable {
    public TextNodeStyle LoadedStyle { get; }

    private readonly TargetCastBarCountdownConfig config;
    private TextNode? textNode;

    private const string StylePath = "TargetCastBarCountdown.PrimaryTargetAlt.style.json";

    private readonly AddonController addonController;

    public unsafe PrimaryTargetAltCastbarController(TargetCastBarCountdownConfig config) {
        this.config = config;

        var defaultStyle = new TextNodeStyle {
            Position = new Vector2(0.0f, -16.0f),
            TextColor = ColorHelper.GetColor(1),
            TextOutlineColor = ColorHelper.GetColor(54),
            FontSize = 20,
            FontType = FontType.Miedinger,
            AlignmentType = AlignmentType.Right,
        };

        LoadedStyle = Config.LoadConfig(StylePath, defaultStyle).Result;
        if (LoadedStyle.TextColor == Vector4.Zero) {
            LoadedStyle = defaultStyle;
            Task.Run(() => LoadedStyle.Save(StylePath));
        }

        LoadedStyle.StyleChanged += styleObj => {
            Task.Run(() => styleObj.Save(StylePath));
            LoadedStyle.ApplyStyle(textNode);
        };

        addonController = new AddonController {
            AddonName = "_TargetInfo",
            OnPostSetup = OnAddonSetup,
            OnFinalize = OnAddonFinalize,
            OnPreUpdate = OnAddonRefresh,
        };
    }

    public async Task EnableAsync()
        => await addonController.EnableAsync();

    public async ValueTask DisposeAsync()
        => await addonController.DisposeAsync();

    private unsafe void OnAddonSetup(AtkUnitBase* addon) {
        var targetNode = addon->GetNodeById(15);
        if (targetNode is null) return;

        textNode = new TextNode {
            Size = new Vector2(82.0f, 22.0f),
            Position = new Vector2(0.0f, -16.0f),
            FontSize = 20,
            TextFlags = TextFlags.Edge,
            TextColor = ColorHelper.GetColor(1),
            TextOutlineColor = ColorHelper.GetColor(23),
            FontType = FontType.Miedinger,
            AlignmentType = AlignmentType.Center,
        };

        LoadedStyle.ApplyStyle(textNode);
        textNode.AttachNode(targetNode);
    }

    private unsafe void OnAddonRefresh(AtkUnitBase* addon) {
        if (IClientState.Get().IsPvP || !config.PrimaryTarget) {
            textNode?.String = string.Empty;
            return;
        }

        textNode?.String = ITargetManager.Get().GetTarget()?.GetCastTimeString;
    }

    private unsafe void OnAddonFinalize(AtkUnitBase* addon) {
        textNode?.Dispose();
        textNode = null;
    }
}
