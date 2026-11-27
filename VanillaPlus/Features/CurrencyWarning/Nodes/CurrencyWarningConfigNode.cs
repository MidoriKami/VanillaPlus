using System;
using System.Numerics;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.ConfigurationNodes;
using VanillaPlus.Enums;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.ComponentNode;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Features.CurrencyWarning.Nodes;

public class CurrencyWarningConfigNode : EntryConfigurationNode<CurrencyWarningSetting> {
    private CurrencyWarningSetting? ItemData { get; set; }

    private readonly TextNode itemNameTextNode;
    private readonly IconImageNode iconImageNode;
    private readonly MultiStateButtonNode<WarningMode> modeStateButton;
    private readonly NumericInputNode limitInput;
    private readonly TabbedVerticalListNode optionsContainer;

    public CurrencyWarningConfigNode() {
        iconImageNode = new IconImageNode {
            FitTexture = true,
            Alpha = 0.1f,
        };
        iconImageNode.AttachNode(ConfigurationContentNode);

        itemNameTextNode = new TextNode {
            AlignmentType = AlignmentType.Center,
            FontSize = 20,
        };
        itemNameTextNode.AttachNode(ConfigurationContentNode);

        optionsContainer = new TabbedVerticalListNode {
            ItemSpacing = 10.0f,
            TabSize = 25.0f,
            InitialTabbedNodes = [
                new TabbedListEntry(0, modeStateButton = new MultiStateButtonNode<WarningMode> {
                    Size = new Vector2(200.0f, 24.0f),
                    States = [.. Enum.GetValues<WarningMode>()],
                    OnStateChanged = newState => {
                        ItemData?.Mode = newState;
                        SaveConfig?.Invoke();
                    },
                }),
                new TabbedListEntry(1, limitInput = new NumericInputNode {
                    Size = new Vector2(160.0f, 24.0f),
                    OnValueUpdate = newValue => {
                        ItemData?.Limit = newValue;
                        SaveConfig?.Invoke();
                    },
                }),
            ],
        };
        optionsContainer.AttachNode(ConfigurationContentNode);
    }

    protected override void PopulateEntryData(CurrencyWarningSetting entry) {
        ItemData = entry;

        var item = IDataManager.Get().GetItem(entry.ItemId);
        itemNameTextNode.String = item.Name.ToString();
        iconImageNode.IconId = item.Icon;

        modeStateButton.SetValueSilent(entry.Mode);
        limitInput.SetValueSilent(entry.Limit);
        limitInput.Max = (int)item.StackSize;
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        itemNameTextNode.Size = new Vector2(Width, 24.0f);
        itemNameTextNode.Position = new Vector2(0.0f, 20.0f);

        iconImageNode.Size = new Vector2(Width - 40.0f, Height - 40.0f);
        iconImageNode.Position = new Vector2(20.0f, 20.0f);

        optionsContainer.Width = Width - 60.0f;
        optionsContainer.Position = new Vector2(40.0f, 80.0f);
    }
}
