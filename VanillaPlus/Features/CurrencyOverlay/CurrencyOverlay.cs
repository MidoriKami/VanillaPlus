using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Controls.Configuration;
using KamiToolKit.Controls.Search;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Overlays.UiOverlay;
using Lumina.Excel.Sheets;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using VanillaPlus.Features.CurrencyOverlay.Nodes;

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
    private ConfigurationAddon<CurrencySetting, CurrencyOverlayListItemNode, CurrencyOverlayConfigNode>? configAddon;
    private ItemSearchAddon? itemSearchAddon;

    private OverlayController? overlayController;
    private List<CurrencyOverlayNode>? currencyNodes;

    public override async Task OnEnableAsync() {
        currencyNodes = [];

        config = await CurrencyOverlayConfig.Load();

        itemSearchAddon = new ItemSearchAddon {
            InternalName = "CurrencySearch",
            Title = Strings.CurrencyOverlay_CurrencySearchTitle,
            Size = new Vector2(350.0f, 500.0f),
            AllowMultiselect = true,
            OptionsList = [
                .. IDataManager.Get().GetCurrencyItems(),
            ],
        };

        configAddon = new ConfigurationAddon<CurrencySetting, CurrencyOverlayListItemNode, CurrencyOverlayConfigNode> {
            Size = new Vector2(600.0f, 500.0f),
            InternalName = "CurrencyOverlayConfig",
            Title = Strings.CurrencyOverlay_ConfigTitle,
            OptionsList = config.Currencies,
            GetEntrySearchString = entry => IDataManager.Get().GetExcelSheet<Item>().GetRow(entry.ItemId).Name.ToString(),
            AddClicked = OnAddButtonClicked,
            RemoveClicked = OnRemoveButtonClicked,
            SaveConfig = () => config.Save(),
        };

        OpenConfigAction = configAddon.Toggle;

        await IFramework.Get().Run(() => {
            overlayController = new OverlayController();

            foreach (var currencySetting in config.Currencies) {
                var newCurrencyNode = BuildCurrencyNode(currencySetting);
                currencyNodes.Add(newCurrencyNode);
                overlayController.AddNode(newCurrencyNode);
            }
        });

        await configAddon.OpenAsync();
    }

    public override async Task OnDisableAsync() {
        await IFramework.Get().Run(() => overlayController?.Dispose());
        overlayController = null;

        await itemSearchAddon.DisposeAsyncSafe();
        itemSearchAddon = null;

        await configAddon.DisposeAsyncSafe();
        configAddon = null;

        config = null;
    }

    private void OnRemoveButtonClicked(CurrencySetting currencySetting) {
        if (currencyNodes is null) return;
        if (overlayController is null) return;
        if (config is null) return;

        var targetNode = currencyNodes.FirstOrDefault(node => node.Currency == currencySetting);
        if (targetNode is not null) {
            targetNode.DisableEditMode(NodeEditMode.Move | NodeEditMode.Resize);
            overlayController.RemoveNode(targetNode);
            currencyNodes.Remove(targetNode);
        }

        config.Currencies.Remove(currencySetting);
        config.Save();
    }

    private void OnAddButtonClicked() {
        if (config is null) return;
        if (itemSearchAddon is null) return;
        if (currencyNodes is null) return;
        if (overlayController is null) return;

        itemSearchAddon.ConfirmedSelections = searchResult => {
            foreach (var option in searchResult) {
                var newCurrencyOption = new CurrencySetting {
                    ItemId = option.RowId,
                };

                config.Currencies.Add(newCurrencyOption);
                var newCurrencyNode = BuildCurrencyNode(newCurrencyOption);
                currencyNodes.Add(newCurrencyNode);
                overlayController.AddNode(newCurrencyNode);
            }

            configAddon?.OptionsList = config.Currencies;
            config.Save();
        };
        itemSearchAddon.Toggle();
    }

    private unsafe CurrencyOverlayNode BuildCurrencyNode(CurrencySetting setting) {
        var newCurrencyNode = new CurrencyOverlayNode {
            Size = new Vector2(164.0f, 36.0f),
            Currency = setting,
            OnMoveComplete = thisNode => {
                setting.Position = thisNode.Position;
                config?.Save();
            },
        };

        if (setting.Position == Vector2.Zero) {
            newCurrencyNode.Position = (Vector2)AtkStage.Instance()->ScreenSize / 2.0f - new Vector2(164.0f, 36.0f) / 2.0f;
        }
        else {
            newCurrencyNode.Position = setting.Position;
        }

        return newCurrencyNode;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .TextCentered("Butts");
}
