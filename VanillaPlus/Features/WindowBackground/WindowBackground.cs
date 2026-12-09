using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.Interop;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Controls.DataInput;
using KamiToolKit.Controls.Search;
using KamiToolKit.Core.Enums;
using KamiToolKit.Services.Controllers;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using KamiToolKit.UI.Overlays.UiOverlay;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using VanillaPlus.Features.WindowBackground.Nodes;

namespace VanillaPlus.Features.WindowBackground;

public class WindowBackground : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_WindowBackground,
        Description = Strings.ModificationDescription_WindowBackground,
        ImageName = "WindowBackgrounds.png",
        Authors = ["MidoriKami"],
        Type = ModificationType.UserInterface,
        CompatibilityModule = new SimpleTweaksCompatibilityModule("UiAdjustments@DutyListBackground"),
    };

    private WindowBackgroundConfig? config;

    private DynamicAddonController? dynamicAddonController;
    private OverlayController? overlayController;
    private List<WindowBackgroundImageNode>? backgroundImageNodes;

    private ListNode<WindowBackgroundSetting, WindowBackgroundSettingListItemNode>? configListNode;
    private TextButtonNode? removeButtonNode;
    private WindowBackgroundSetting? selectedSetting;
    private TextNode? selectionPromptNode;
    private TextNode? selectedAddonNameNode;
    private VerticalListNode? selectedSettingConfigNode;
    private ColorEditNode? colorEditNode;
    private Vector4ConfigNode? paddingConfigNode;

    public override async Task OnEnableAsync() {
        backgroundImageNodes = [];

        config = await WindowBackgroundConfig.Load();

        await IFramework.Get().Run(() => {
            unsafe {
                overlayController = new OverlayController();

                dynamicAddonController = new DynamicAddonController {
                    AddonNames = [
                        .. config.Settings.Select(setting => setting.AddonName),
                    ],
                    OnSetup = AttachNode,
                    OnFinalize = DetachNode,
                    OnUpdate = UpdateNode,
                };

                dynamicAddonController.Enable();
            }
        });

    }

    public override async Task OnDisableAsync() {
        await IFramework.Get().Run(() => overlayController?.Dispose());
        overlayController = null;

        await IFramework.Get().Run(() => dynamicAddonController?.Dispose());
        dynamicAddonController = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .RatioSplit([0.50f, 0.50f],
            configure => configure.LayoutFill = LayoutFill.Both,
            BuildListSection,
            BuildSettingsSection);

    public override void UnloadConfigUi() {
        configListNode = null;
        removeButtonNode = null;
        selectedSetting = null;
        selectionPromptNode = null;
        selectedAddonNameNode = null;
        selectedSettingConfigNode = null;
        colorEditNode = null;
        paddingConfigNode = null;
    }

    private void BuildListSection(NodeBuilder leftSplit) => leftSplit
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.WindowBackground_ConfigTitle, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .TextButton("Add", OnAddClicked)
            .TextButton("Remove", OnRemoveClicked, out removeButtonNode, configure => configure.IsEnabled = false)
            .Spacer(6.0f)
            .List(config?.Settings ?? [], OnSettingSelected, out configListNode, configure => configure.ItemSpacing = 2.0f),
        configure => configure.ItemSpacing = 6.0f);

    private void BuildSettingsSection(NodeBuilder rightSplit) => rightSplit
        .FittedContent(contentBuilder => contentBuilder
            .TextWarningFilled(Strings.SelectionPrompt, out selectionPromptNode)
            .VerticalList(BuildSelectedSettingConfig, out selectedSettingConfigNode, configure => configure.IsVisible = false));

    private void BuildSelectedSettingConfig(NodeBuilder settingsBuilder) {
        var defaultColor = GetDefaultBackgroundColor();

        settingsBuilder
            .Spacer(10.0f)
            .TextCentered(string.Empty, 18, out selectedAddonNameNode)
            .Spacer(40.0f)
            .TextCentered(Strings.WindowBackground_CategoryBackgroundColor, 16)
            .Separator()
            .Spacer(6.0f)
            .ColorEditRow(Strings.Color, defaultColor, defaultColor, newValue => {
                selectedSetting?.Color = newValue;
                config?.Save();
            }, out colorEditNode)
            .Spacer(10.0f)
            .TextCentered(Strings.WindowBackground_CategoryPaddingSize, 16)
            .Separator()
            .Spacer(6.0f)
            .AddNode(paddingConfigNode = new Vector4ConfigNode {
                Size = new Vector2(300.0f, 96.0f),
            });

        paddingConfigNode.OnValueChanged = OnPaddingChanged;
    }

    private static Vector4 GetDefaultBackgroundColor()
        => KnownColor.Black.Vector() with { W = 0.50f };

    private void OnSettingSelected(WindowBackgroundSetting setting) {
        selectedSetting = setting;

        removeButtonNode?.IsEnabled = true;
        selectionPromptNode?.IsVisible = false;
        selectedSettingConfigNode?.IsVisible = true;
        selectedAddonNameNode?.String = setting.AddonName;
        colorEditNode?.CurrentColor = setting.Color;

        if (paddingConfigNode is null) return;

        paddingConfigNode.OnValueChanged = null;
        paddingConfigNode.Value = setting.PaddingVector;
        paddingConfigNode.OnValueChanged = OnPaddingChanged;
    }

    private void OnPaddingChanged(Vector4 newValue) {
        if (selectedSetting is null) return;

        selectedSetting.PaddingVector = newValue;
        config?.Save();
    }

    private async void OnAddClicked() {
        try {
            if (config is null || dynamicAddonController is null) return;

            var loadedAddons = GetLoadedAddons();
            if (loadedAddons.Count is 0) return;

            var addonNames = loadedAddons.ToDictionary(addon => addon.Addon, addon => addon.Name);
            var selectedAddons = await WindowSearchAddon.ShowAsync(addonNames.Keys, CancellationToken);
            if (selectedAddons is null) return;
            if (selectedAddons.Count is 0) return;

            var selectedNames = selectedAddons
                .Where(addonNames.ContainsKey)
                .Select(addon => addonNames[addon])
                .Distinct()
                .ToList();

            if (selectedNames.Count is 0) return;

            await IFramework.Get().Run(() => {
                if (config is null) return;
                if (dynamicAddonController is null) return;

                foreach (var addonName in selectedNames) {
                    if (config.Settings.Any(setting => setting.AddonName == addonName)) continue;

                    config.Settings.Add(new WindowBackgroundSetting {
                        AddonName = addonName,
                    });
                    dynamicAddonController.AddAddon(addonName);
                }

                config.Save();
                configListNode?.Options = config.Settings;
            }, CancellationToken);
        }
        catch (Exception exception) {
            IPluginLog.Get().Error(exception, "Failed to add window backgrounds from window search.");
        }
    }

    private void OnRemoveClicked() {
        if (config is null) return;
        if (selectedSetting is null) return;

        var removedSetting = selectedSetting;
        config.Settings.Remove(removedSetting);

        if (!config.Settings.Any(setting => setting.AddonName == removedSetting.AddonName)) {
            dynamicAddonController?.RemoveAddon(removedSetting.AddonName);
        }

        config.Save();
        configListNode?.Options = config.Settings;

        selectedSetting = null;
        selectedSettingConfigNode?.IsVisible = false;
        selectionPromptNode?.IsVisible = true;
        removeButtonNode?.IsEnabled = false;
    }

    private static unsafe List<(Pointer<AtkUnitBase> Addon, string Name)> GetLoadedAddons() {
        var loadedAddons = new List<(Pointer<AtkUnitBase> Addon, string Name)>();
        var addonNames = new HashSet<string>();

        foreach (var addon in RaptureAtkUnitManager.Instance()->AllLoadedUnitsList.Entries) {
            if (addon.Value is null) continue;

            var addonName = addon.Value->NameString;
            if (addonName is "NamePlate" || !addonNames.Add(addonName)) continue;

            loadedAddons.Add((addon, addonName));
        }

        return loadedAddons;
    }

    private unsafe void AttachNode(AtkUnitBase* addon) {
        if (config is null) return;
        if (backgroundImageNodes is null) return;
        if (overlayController is null) return;

        var newNode = new WindowBackgroundImageNode {
            Position = -new Vector2(15.0f, 15.0f),
            Settings = config.GetSettings(addon->NameString),
        };

        if (addon->WindowNode is not null) {
            var targetNode = GetWindowNineGridNode(addon->WindowNode);
            if (targetNode is null) return;

            newNode.AttachNode(targetNode, NodePosition.BeforeTarget);
        }
        else {
            newNode.IsOverlayNode = true;
            overlayController.AddNode(newNode);
        }

        backgroundImageNodes.Add(newNode);
    }

    private unsafe void UpdateNode(AtkUnitBase* addon) {
        if (config is null) return;
        if (backgroundImageNodes is null) return;

        var addonNodes = backgroundImageNodes
            .Where(node => !node.IsOverlayNode)
            .Where(node => node.Settings.AddonName == addon->NameString);

        foreach (var node in addonNodes) {
            node.Update();
        }
    }

    private unsafe void DetachNode(AtkUnitBase* addon) {
        if (backgroundImageNodes is null) return;
        if (overlayController is null) return;

        foreach (var node in backgroundImageNodes.Where(node => node.Settings.AddonName == addon->NameString)) {
            if (node.IsOverlayNode) {
                overlayController.RemoveNode(node);
            }

            node.Dispose();
        }

        backgroundImageNodes.RemoveAll(node => node.Settings.AddonName == addon->NameString);
    }

    private static unsafe AtkResNode* GetWindowNineGridNode(AtkComponentNode* windowNode) {
        foreach (var node in windowNode->Component->UldManager.Nodes) {
            if (node.Value is null) continue;
            if (node.Value->GetNodeType() is NodeType.NineGrid) {
                return node.Value;
            }
        }

        return null;
    }
}
