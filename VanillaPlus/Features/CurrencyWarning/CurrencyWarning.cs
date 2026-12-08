using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Controls.Search;
using KamiToolKit.Core.Enums;
using KamiToolKit.Data.ListItemNodes;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using KamiToolKit.UI.Overlays.UiOverlay;
using Lumina.Excel.Sheets;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using VanillaPlus.Features.CurrencyWarning.Nodes;

namespace VanillaPlus.Features.CurrencyWarning;

public class CurrencyWarning : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.CurrencyWarning_DisplayName,
        Description = Strings.CurrencyWarning_Description,
        ImageName = "CurrencyWarning.png",
        Type = ModificationType.NewOverlay,
        Authors = ["Zeffuro"],
    };

    private CurrencyWarningConfig? config;

    private OverlayController? overlayController;

    private ListNode<Item, CompactItemListItemNode>? warningSettingsListNode;
    private Regex? warningSearchRegex;
    private TextButtonNode? removeButton;
    private CurrencyWarningSetting? selectedSetting;

    private CenteredIconNode? selectedItemBackground;
    private TextNode? selectionPrompt;
    private TextNode? selectedItemName;
    private VerticalListNode? selectedItemConfig;
    private DropDownNode<WarningMode>? warningModeDropdown;
    private NumericInputNode? limitInput;

    public override async Task OnEnableAsync() {
        config = await CurrencyWarningConfig.Load();

        if (!config.IsConfigured) {
            config.IsMoveable = true;
            config.IsConfigured = true;
            await config.Save();
        }

        await IFramework.Get().Run(() => {
            overlayController = new OverlayController();

            var tooltipNode = new CurrencyTooltipNode {
                Config = config,
                IsVisible = false,
            };
            overlayController.AddNode(tooltipNode);

            var warningNode = new CurrencyWarningOverlayNode {
                Config = config,
                Size = new Vector2(48.0f, 48.0f),
                TooltipNode = tooltipNode,
                OnMoveComplete = thisNode => {
                    config?.Position = thisNode.Position;
                    config?.Save();
                },
            };

            overlayController.AddNode(warningNode);
        });
    }

    public override async Task OnDisableAsync() {
        await overlayController.DisposeAsyncSafe();
        overlayController = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .TabbedContent(tabBuilder => tabBuilder
            .AddTab(Strings.CurrencyWarning_ListTitle, BuildWarningSettingsTab)
            .AddTab(Strings.CurrencyWarning_CategoryGeneral, BuildGeneralSettingsTab));

    public override void UnloadConfigUi() {
        warningSettingsListNode = null;
        warningSearchRegex = null;
        removeButton = null;
        selectedSetting = null;
        selectedItemBackground = null;
        selectionPrompt = null;
        selectedItemName = null;
        selectedItemConfig = null;
        warningModeDropdown = null;
        limitInput = null;
    }

    private void BuildWarningSettingsTab(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .RatioSplit([0.4f, 0.6f],
            configure => configure.LayoutFill = LayoutFill.Both,
            BuildListSection,
            BuildConfigSection);

    private void BuildConfigSection(NodeBuilder rightSplit) => rightSplit
        .FittedContent(contentBuilder => contentBuilder.TextWarningFilled(Strings.SelectionPrompt, out selectionPrompt)
            .AddNode(selectedItemBackground = new CenteredIconNode {
                Alpha = 0.075f,
                IsVisible = false,
            })
            .VerticalList(optionsBuilder => optionsBuilder
                .Spacer(10.0f)
                .TextCentered(string.Empty, 18, out selectedItemName)
                .Spacer(40.0f)
                .TextCentered("Warning", 16)
                .Separator()
                .Spacer(6.0f)
                .Row("Mode", rowBuilder => rowBuilder
                    .Combo([.. Enum.GetValues<WarningMode>()], WarningMode.Above, newValue => {
                        selectedSetting?.Mode = newValue;
                        config?.Save();
                    }, mode => mode.Description, out warningModeDropdown))
                .Row("Limit", rowBuilder => rowBuilder
                    .InputInt(0, 0, int.MaxValue, newValue => {
                        selectedSetting?.Limit = newValue;
                        config?.Save();
                    }, out limitInput)),
            out selectedItemConfig, configure => configure.IsVisible = false));

    private void BuildListSection(NodeBuilder leftSplit) => leftSplit
            .VerticalList(listBuilder => listBuilder
                .TextCentered(Strings.CurrencyWarning_ListTitle, 18)
                .TextButton("Add", OnAddClicked)
                .TextButton("Remove", OnRemoveClicked, out removeButton, button => button.IsEnabled = false)
                .List(GetFilteredWarningSettings(), OnItemSelected, out warningSettingsListNode, list => list.ItemSpacing = 2.0f),
            list => list.ItemSpacing = 6.0f);

    private void BuildGeneralSettingsTab(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .RatioSplit([0.5f, 0.5f],
            configure => configure.LayoutFill = LayoutFill.Both,
            BuildGeneralSection,
            BuildTargetValueSection);

    private void BuildTargetValueSection(NodeBuilder rightSplit) => rightSplit
        .VerticalList(optionsBuilder => optionsBuilder.TextCentered(Strings.CurrencyWarning_CategoryBelowTargetWarning, 18)
        .Separator()
        .Spacer(6.0f)
        .ColorEdit4(Strings.CurrencyWarning_LabelTooltipTextColor, config?.LowColor ?? KnownColor.Yellow.Vector(), KnownColor.Yellow.Vector(), newValue => {
            config?.LowColor = newValue;
            config?.Save();
        })
        .Spacer(6.0f)
        .IconSelect("Below warning icon", config?.LowIcon ?? 60073u, newValue => {
            config?.LowIcon = newValue;
            config?.Save();
        })
        .Spacer(10.0f)
        .TextCentered(Strings.CurrencyWarning_CategoryAboveTargetWarning, 18)
        .Separator()
        .Spacer(6.0f)
        .ColorEdit4(Strings.CurrencyWarning_LabelTooltipTextColor, config?.HighColor ?? KnownColor.OrangeRed.Vector(), KnownColor.OrangeRed.Vector(), newValue => {
            config?.HighColor = newValue;
            config?.Save();
        })
        .Spacer(6.0f)
        .IconSelect("Above warning icon", config?.HighIcon ?? 60074u, newValue => {
            config?.HighIcon = newValue;
            config?.Save();
        }));

    private void BuildGeneralSection(NodeBuilder leftSplit) => leftSplit
        .VerticalList(optionsBuilder => optionsBuilder.TextCentered(Strings.CurrencyWarning_CategoryGeneral, 18)
        .Separator()
        .Spacer(6.0f)
        .CheckboxRow(Strings.CurrencyWarning_EnableMoving, config?.IsMoveable ?? false, newValue => {
            config?.IsMoveable = newValue;
        })
        .CheckboxRow(Strings.CurrencyWarning_PlayAnimations, config?.PlayAnimations ?? false, newValue => {
            config?.PlayAnimations = newValue;
            config?.Save();
        })
        .CheckboxRow(Strings.CurrencyWarning_LabelHideInDuties, config?.HideInDuties ?? true, newValue => {
            config?.HideInDuties = newValue;
            config?.Save();
        })
        .Row(Strings.CurrencyWarning_IconScale, rowBuilder => rowBuilder.FloatSlider(config?.Scale ?? 1.0f, 0.25f, 4.0f, newValue => {
            config?.Scale = newValue;
            config?.Save();
        })));

    private void OnItemSelected(Item item) {
        selectedSetting = config?.WarningSettings.FirstOrDefault(setting => setting.ItemId == item.RowId);

        if (selectedSetting is null) return;

        removeButton?.IsEnabled = true;
        selectionPrompt?.IsVisible = false;
        selectedItemBackground?.IsVisible = true;
        selectedItemBackground?.IconId = item.Icon;
        selectedItemName?.String = item.Name;
        selectedItemConfig?.IsVisible = true;
        warningModeDropdown?.SetValueSilent(selectedSetting.Mode);
        limitInput?.Max = (int)item.StackSize;
        limitInput?.SetValueSilent(selectedSetting.Limit);
    }

    private List<Item> GetFilteredWarningSettings() => config?.WarningSettings
        .Select(setting => IDataManager.Get().GetExcelSheet<Item>().GetRow(setting.ItemId))
        .Where(item => warningSearchRegex?.IsMatch(item.Name.ToString()) ?? true)
        .ToList() ?? [];

    private async void OnAddClicked() {
        try {
            if (config is null) return;

            var selectedItems = await CurrencySearchAddon.ShowAsync(CancellationToken);
            if (selectedItems is null) return;
            if (selectedItems.Count is 0) return;

            // Prevent adding duplicates.
            var newResults = selectedItems
                .Where(item => config.WarningSettings
                    .All(existingConfig => existingConfig.ItemId != item.RowId))
                .ToList();

            await IFramework.Get().Run(() => {
                foreach (var option in newResults) {
                    config?.WarningSettings.Add(new CurrencyWarningSetting {
                        ItemId = option.RowId,
                        Mode = WarningMode.Above,
                        Limit = (int)option.StackSize,
                    });
                }

                config?.Save();
                warningSettingsListNode?.Options = GetFilteredWarningSettings();
            }, CancellationToken);
        }
        catch (Exception exception) {
            IPluginLog.Get().Error(exception, "Failed to add currency warnings from item search.");
        }
    }

    private void OnRemoveClicked() {
        if (config is null) return;
        if (selectedSetting is null) return;

        config?.WarningSettings.Remove(selectedSetting);
        config?.Save();

        warningSettingsListNode?.Options = GetFilteredWarningSettings();
        selectedSetting = null;
        selectedItemConfig?.IsVisible = false;
        selectedItemBackground?.IsVisible = false;
        selectionPrompt?.IsVisible = true;
        removeButton?.IsEnabled = false;
    }
}
