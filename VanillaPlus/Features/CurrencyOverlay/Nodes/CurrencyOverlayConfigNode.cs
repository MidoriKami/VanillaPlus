using System;
using System.Numerics;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Configuration;
using KamiToolKit.Controls.ConfigurationNodes;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.ComponentNode;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Features.CurrencyOverlay.Nodes;

/// <summary>
/// Implementation of <see cref="EntryConfigurationNode{T}"/> for use in <see cref="ConfigurationAddon{T,TU,TV}"/>
/// Used in <see cref="CurrencyOverlay"/>.
/// </summary>
public class CurrencyOverlayConfigNode : EntryConfigurationNode<CurrencySetting> {

    private readonly TextNode itemNameTextNode;
    private readonly IconImageNode iconImageNode;
    private readonly CheckboxNode enableLowLimitCheckbox;
    private readonly NumericInputNode lowLimitInputNode;
    private readonly CheckboxNode enableHighLimitCheckbox;
    private readonly NumericInputNode highLimitInputNode;
    private readonly CheckboxNode reverseIconCheckbox;
    private readonly CheckboxNode reverseTextCheckbox;
    private readonly CheckboxNode allowMovingCheckbox;
    private readonly FloatSliderNode scaleSliderNode;
    private readonly CheckboxNode fadeIfNoWarningsCheckbox;
    private readonly FloatSliderNode fadeSliderNode;
    private readonly TabbedVerticalListNode layoutNode;

    public CurrencyOverlayConfigNode() {
        iconImageNode = new IconImageNode {
            FitTexture = true,
            Alpha = 0.1f,
        };
        iconImageNode.AttachNode(ConfigurationContentNode);

        itemNameTextNode = new TextNode {
            AlignmentType = AlignmentType.Center,
            FontSize = 18,
        };
        itemNameTextNode.AttachNode(ConfigurationContentNode);

        layoutNode = new TabbedVerticalListNode {
            ItemSpacing = 6.0f,
            StretchWidth = true,
            NavIndex = 150,
            NavLeft = 1,
        };

        layoutNode.AddNode(0, enableLowLimitCheckbox = new CheckboxNode {
            Height = 24.0f,
            String = Strings.CurrencyOverlay_LabelWarnBelowLimit,
            OnChecked = newValue => {
                ItemData?.EnableLowLimit = newValue;
                SaveConfig?.Invoke();
            },
        });

        layoutNode.AddNode(1, lowLimitInputNode = new NumericInputNode {
            Height = 24.0f,
            OnValueUpdate = newValue => {
                ItemData?.LowLimit = newValue;
                SaveConfig?.Invoke();
            },
        });

        layoutNode.AddNode(0, enableHighLimitCheckbox = new CheckboxNode {
            Height = 24.0f,
            String = Strings.CurrencyOverlay_LabelWarnAboveLimit,
            OnChecked = newValue => {
                ItemData?.EnableHighLimit = newValue;
                SaveConfig?.Invoke();
            },
        });

        layoutNode.AddNode(1, highLimitInputNode = new NumericInputNode {
            Height = 24.0f,
            OnValueUpdate = newValue => {
                ItemData?.HighLimit = newValue;
                SaveConfig?.Invoke();
            },
        });

        layoutNode.AddNode(0, [
            reverseIconCheckbox = new CheckboxNode {
                Height = 24.0f,
                String = Strings.CurrencyOverlay_LabelReverseIconPosition,
                OnChecked = newValue => {
                    ItemData?.IconReversed = newValue;
                    SaveConfig?.Invoke();
                },
            },
            reverseTextCheckbox = new CheckboxNode {
                Height = 24.0f,
                String = Strings.CurrencyOverlay_LabelReverseTextPosition,
                OnChecked = newValue => {
                    ItemData?.TextReversed = newValue;
                    SaveConfig?.Invoke();
                },
            },
            allowMovingCheckbox = new CheckboxNode {
                Height = 24.0f,
                String = Strings.CurrencyOverlay_LabelEnableMoving,
                OnChecked = newValue => {
                    ItemData?.IsNodeMoveable = newValue;
                    SaveConfig?.Invoke();
                },
            },
            new CategoryTextNode {
                Height = 24.0f,
                String = Strings.CurrencyOverlay_LabelScale,
            },
            scaleSliderNode = new FloatSliderNode {
                Height = 24.0f,
                Min = 0.50f,
                Max = 3.00f,
                OnValueUpdate = newValue => {
                    ItemData?.Scale = newValue;
                    SaveConfig?.Invoke();
                },
            },
            fadeIfNoWarningsCheckbox = new CheckboxNode {
                Height = 24.0f,
                String = Strings.CurrencyOverlay_LabelFadeIfNoWarnings,
                OnChecked = newValue => {
                    ItemData?.FadeIfNoWarnings = newValue;
                    SaveConfig?.Invoke();
                },
            },
            new CategoryTextNode {
                Height = 24.0f,
                String = Strings.CurrencyOverlay_LabelFadePercentage,
            },
            fadeSliderNode = new FloatSliderNode {
                Height = 24.0f,
                Min = 0.0f,
                Max = 0.90f,
                OnValueUpdate = newValue => {
                    ItemData?.FadePercent = newValue;
                    SaveConfig?.Invoke();
                },
            },
        ]);

        layoutNode.AttachNode(ConfigurationContentNode);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        itemNameTextNode.Size = new Vector2(Width, 24.0f);
        itemNameTextNode.Position = new Vector2(0.0f, 20.0f);

        var smallerDimension = Math.Min(Width, Height);

        iconImageNode.Size = new Vector2(smallerDimension - 40.0f, smallerDimension - 40.0f);
        iconImageNode.Position = new Vector2(20.0f, Height / 2.0f - iconImageNode.Height / 2.0f);

        layoutNode.Size = new Vector2(Width, Height - itemNameTextNode.Bounds.Bottom - 12.0f);
        layoutNode.Position = new Vector2(0.0f, itemNameTextNode.Bounds.Bottom + 12.0f);
    }

    private CurrencySetting? ItemData { get; set; }

    protected override void PopulateEntryData(CurrencySetting entry) {
        ItemData = entry;

        var itemInfo = IDataManager.Get().GetItem(entry.ItemId);

        iconImageNode.IconId = itemInfo.Icon;
        iconImageNode.IsVisible = iconImageNode.IconId is not 0;

        itemNameTextNode.String = itemInfo.Name.ToString();

        enableLowLimitCheckbox.SetValueSilent(entry.EnableLowLimit);
        lowLimitInputNode.SetValueSilent(entry.LowLimit);
        enableHighLimitCheckbox.SetValueSilent(entry.EnableHighLimit);
        highLimitInputNode.SetValueSilent(entry.HighLimit);
        reverseIconCheckbox.SetValueSilent(entry.IconReversed);
        reverseTextCheckbox.SetValueSilent(entry.TextReversed);
        allowMovingCheckbox.SetValueSilent(entry.IsNodeMoveable);
        scaleSliderNode.SetValueSilent(entry.Scale);
        fadeIfNoWarningsCheckbox.SetValueSilent(entry.FadeIfNoWarnings);
        fadeSliderNode.SetValueSilent(entry.FadePercent);
    }
}
