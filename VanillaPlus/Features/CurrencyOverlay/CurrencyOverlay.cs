using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Controls.Search;
using KamiToolKit.Core.Enums;
using KamiToolKit.Data.ListItemNodes;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using Lumina.Excel.Sheets;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.CurrencyOverlay;

public class CurrencyOverlay : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_CurrencyOverlay,
        Description = Strings.ModificationDescription_CurrencyOverlay,
        ImageName = "CurrencyOverlay.png",
        Type = ModificationType.NewOverlay,
        Authors = ["MidoriKami"],
    };

    private CurrencyOverlayConfig? config;

    private List<CurrencyOverlayNode>? currencyNodes;

    // Controls
    private ListNode<Item, ItemListItemNode>? configList;
    private TextButtonNode? removeButton;
    private CurrencySetting? selectedConfig;

    // Config
    private CenteredIconNode? backgroundImage;
    private TextNode? itemName;
    private VerticalListNode? configContainer;
    private TextNode? warningText;
    private CheckboxNode? enableLowLimit;
    private NumericInputNode? lowLimitValue;
    private CheckboxNode? enableHighLimit;
    private NumericInputNode? highLimitValue;
    private CheckboxNode? reverseIcon;
    private CheckboxNode? reverseText;
    private CheckboxNode? enableMoving;
    private FloatSliderNode? scaleSlider;
    private CheckboxNode? fadeWhenSatisfied;
    private FloatSliderNode? fadePercent;

    public override async Task OnEnableAsync() {
        config = await CurrencyOverlayConfig.Load();

        currencyNodes = [];

        foreach (var currencySetting in config.Currencies) {

            // Each overlay gets added one frame after another, this might make the feature take a long time to initialize
            // if the user has a lot of currencies added. Might consider doing them all at once if people complain.
            await INativeOverlayProvider.Get().AddNodeAsync(() => {
                var newCurrencyNode = BuildCurrencyNode(currencySetting);
                currencyNodes.Add(newCurrencyNode);
                return newCurrencyNode;
            }, 4);
        }
    }

    public override async Task OnDisableAsync() {
        foreach (var currencyNode in currencyNodes ?? []) {
            await INativeOverlayProvider.Get().DisposeNodeAsync(currencyNode, 4);
        }
        currencyNodes?.Clear();
        currencyNodes = null;

        config = null;
    }

    private CurrencyOverlayNode BuildCurrencyNode(CurrencySetting setting) => new() {
        Size = new Vector2(164.0f, 36.0f),
        Currency = setting,
        OnMoveComplete = thisNode => {
            setting.Position = thisNode.Position;
            config?.Save();
        },
    };

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .RatioSplit([0.4f, 0.6f],
            configure: configure => {
                configure.LayoutFill = LayoutFill.Both;
            },
            BuildOptionList,
            BuildOptionConfig);

    private void BuildOptionList(NodeBuilder nodeBuilder) => nodeBuilder
        .VerticalList(listBuilder => listBuilder
            .TextCentered("Tracked Currencies", 18)
            .TextButton("Add", OnAddButtonClicked)
            .TextButton("Remove", OnRemoveButtonClicked, out removeButton, removeConfigure => {
                removeConfigure.IsEnabled = false;
            })
            .List(GetConfigItems(), OnItemSelected, out configList, listConfigure => {
                listConfigure.ItemSpacing = 2.0f;
            }),
        listConfigure => {
            listConfigure.ItemSpacing = 6.0f;
        });

    private void BuildOptionConfig(NodeBuilder nodeBuilder) => nodeBuilder
        .FittedContent(builder => builder
            .TextWarningFilled(Strings.Common_SelectionPrompt, out warningText)
            .AddNode(backgroundImage = new CenteredIconNode {
                Alpha = 0.075f,
                IsVisible = false,
            })
            .VerticalList(optionsBuilder => optionsBuilder
                .Spacer(10.0f)
                .TextCentered("ITEM_NAME", 18, out itemName)
                .Spacer(40.0f)
                .TextCentered("Warning", 16)
                .Separator()
                .Spacer(6.0f)
                .CheckboxRow(Strings.CurrencyOverlay_LabelWarnBelowLimit, false, newValue => {
                    selectedConfig?.EnableLowLimit = newValue;
                    config?.Save();
                }, out enableLowLimit)
                .InputIntRow(Strings.CurrencyWarning_TooltipBelowLimit, 0, 0, 9999, newValue => {
                    selectedConfig?.LowLimit = newValue;
                    config?.Save();
                }, out lowLimitValue)
                .CheckboxRow(Strings.CurrencyOverlay_LabelWarnAboveLimit, false, newValue => {
                    selectedConfig?.EnableHighLimit = newValue;
                    config?.Save();
                }, out enableHighLimit)
                .InputIntRow(Strings.CurrencyWarning_TooltipAboveLimit, 0, 0, 9999, newValue => {
                    selectedConfig?.HighLimit = newValue;
                    config?.Save();
                }, out highLimitValue)
                .Spacer(10.0f)
                .TextCentered("Layout", 16)
                .Separator()
                .Spacer(6.0f)
                .CheckboxRow(Strings.CurrencyOverlay_LabelReverseIconPosition, false, newValue => {
                    selectedConfig?.IconReversed = newValue;
                    config?.Save();
                }, out reverseIcon)
                .CheckboxRow(Strings.CurrencyOverlay_LabelReverseTextPosition, false, newValue => {
                    selectedConfig?.TextReversed = newValue;
                    config?.Save();
                }, out reverseText)
                .CheckboxRow(Strings.CurrencyOverlay_LabelEnableMoving, false, newValue => {
                    selectedConfig?.IsNodeMoveable = newValue;
                }, out enableMoving)
                .FloatSliderRow(Strings.CurrencyOverlay_LabelScale, 0.0f, 0.5f, 5.0f, newValue => {
                    selectedConfig?.Scale = newValue;
                    config?.Save();
                }, out scaleSlider)
                .Spacer(10.0f)
                .TextCentered("Appearance", 16)
                .Separator()
                .Spacer(6.0f)
                .CheckboxRow(Strings.CurrencyOverlay_LabelFadeIfNoWarnings, false, newValue => {
                    selectedConfig?.FadeIfNoWarnings = newValue;
                    config?.Save();
                }, out fadeWhenSatisfied)
                .FloatSliderRow(Strings.CurrencyOverlay_LabelFadePercentage, 0.0f, 0.0f, 0.9f, newValue => {
                    selectedConfig?.FadePercent = newValue;
                    config?.Save();
                }, out fadePercent), out configContainer, configure => configure.IsVisible = false
                ));

    public override void UnloadConfigUi() {
        configList = null;
        removeButton = null;
        backgroundImage = null;
        itemName = null;
        configContainer = null;
        warningText = null;
        enableLowLimit = null;
        lowLimitValue = null;
        enableHighLimit = null;
        highLimitValue = null;
        reverseIcon = null;
        reverseText = null;
        enableMoving = null;
        scaleSlider = null;
        fadeWhenSatisfied = null;
        fadePercent = null;
    }

    private void OnItemSelected(Item item) {
        removeButton?.IsEnabled = true;

        warningText?.IsVisible = false;
        configContainer?.IsVisible = true;
        backgroundImage?.IsVisible = true;
        backgroundImage?.IconId = item.Icon;

        itemName?.String = item.Name;

        selectedConfig = config?.Currencies.FirstOrDefault(setting => setting.ItemId == item.RowId);

        if (selectedConfig is null) return;

        enableLowLimit?.SetValueSilent(selectedConfig.EnableLowLimit);
        lowLimitValue?.SetValueSilent(selectedConfig.LowLimit);
        enableHighLimit?.SetValueSilent(selectedConfig.EnableHighLimit);
        highLimitValue?.SetValueSilent(selectedConfig.HighLimit);
        reverseIcon?.SetValueSilent(selectedConfig.IconReversed);
        reverseText?.SetValueSilent(selectedConfig.TextReversed);
        enableMoving?.SetValueSilent(selectedConfig.IsNodeMoveable);
        scaleSlider?.SetValueSilent(selectedConfig.Scale);
        fadeWhenSatisfied?.SetValueSilent(selectedConfig.FadeIfNoWarnings);
        fadePercent?.SetValueSilent(selectedConfig.FadePercent);
    }

    private List<Item> GetConfigItems()
        => config?.Currencies
               .Select(entry => IDataManager.Get().GetExcelSheet<Item>().GetRow(entry.ItemId))
               .ToList() ?? [];

    private async void OnAddButtonClicked() {
        try {
            if (config is null) return;
            if (currencyNodes is null) return;

            var searchResult = await CurrencySearchAddon.ShowAsync(CancellationToken);
            if (searchResult is null) return;
            if (searchResult.Count is 0) return;

            // Prevent adding duplicates.
            var newResults = searchResult
                .Where(item => config.Currencies
                    .All(existingConfig => existingConfig.ItemId != item.RowId))
                .ToList();

            if (newResults.Count is 0) return;

            await IFramework.Get().Run(() => {
                foreach (var option in newResults) {
                    var newCurrencyOption = new CurrencySetting {
                        ItemId = option.RowId,
                    };

                    config.Currencies.Add(newCurrencyOption);
                    var newCurrencyNode = BuildCurrencyNode(newCurrencyOption);
                    currencyNodes.Add(newCurrencyNode);
                    INativeOverlayProvider.Get().AddNode(newCurrencyNode, 13);
                }

                config.Save();

                configList?.Options = GetConfigItems();
            }, CancellationToken);
        }
        catch (Exception exception) {
            IPluginLog.Get().Error(exception, "Failed to add currencies from item search.");
        }
    }

    private void OnRemoveButtonClicked() {
        if (selectedConfig is null) return;

        var targetNode = currencyNodes?.FirstOrDefault(node => node.Currency == selectedConfig);
        if (targetNode is not null) {
            targetNode.DisableEditMode(NodeEditMode.Move | NodeEditMode.Resize);
            INativeOverlayProvider.Get().RemoveNode(targetNode, 13);
            targetNode.Dispose();
            currencyNodes?.Remove(targetNode);
        }

        config?.Currencies.Remove(selectedConfig);
        config?.Save();

        configList?.Options = GetConfigItems();

        configContainer?.IsVisible = false;
        backgroundImage?.IsVisible = false;
        warningText?.IsVisible = true;
        removeButton?.IsEnabled = false;
    }
}
