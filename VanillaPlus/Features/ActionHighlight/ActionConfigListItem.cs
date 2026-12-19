using System.Linq;
using System.Numerics;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using Lumina.Excel.Sheets;

namespace VanillaPlus.Features.ActionHighlight;

public class ActionConfigListItem : ListItemNode<Action>, IListItemNode {

    /// <inheritdoc/>
    public static float ItemHeight => 24.0f;

    /// <inheritdoc/>
    protected override void SetNodeData(Action itemData) {
        if (ReferenceData is not (ClassJob classJob, AntsConfig config)) return;

        var classJobConfig = config.ClassJobConfigs.FirstOrDefault(actionSetting => actionSetting.ClassJobId == classJob.RowId);
        var actionConfig = classJobConfig?.ActionSettings.FirstOrDefault(action => action.ActionId == itemData.RowId);

        icon.IconId = itemData.Icon;
        icon.ActionTooltip = itemData.RowId;
        text.String = itemData.Name;

        checkbox.SetValueSilent(actionConfig?.IsEnabled ?? false);
        checkbox.OnChecked = newValue => {
            if (actionConfig is not null) {
                actionConfig.IsEnabled = newValue;
            }
            else {
                actionConfig = new AntsActionSetting {
                    IsEnabled = true,
                    ActionId = itemData.RowId,
                    ThresholdMs = config.PreAntTimeMs,
                };

                var jobConfig = GetOrCreateClassJobConfig(classJob, config);
                jobConfig.ActionSettings.Add(actionConfig);
            }
            config.Save();
        };

        numericInput.SetValueSilent(actionConfig?.ThresholdMs ?? config.PreAntTimeMs);
        numericInput.OnValueUpdate = newValue => {
            if (actionConfig is not null) {
                actionConfig.ThresholdMs = newValue;
            }
            else {
                actionConfig = new AntsActionSetting {
                    IsEnabled = false,
                    ActionId = itemData.RowId,
                    ThresholdMs = newValue,
                };

                var jobConfig = GetOrCreateClassJobConfig(classJob, config);
                jobConfig.ActionSettings.Add(actionConfig);
            }
            config.Save();
        };
    }

    private static AntsClassJobConfig GetOrCreateClassJobConfig(ClassJob classJob, AntsConfig config) {
        if (!config.ClassJobConfigs.Any(entry => entry.ClassJobId == classJob.RowId)) {
            var classJobConfig = new AntsClassJobConfig {
                ClassJobId = classJob.RowId,
            };
            config.ClassJobConfigs.Add(classJobConfig);
            return classJobConfig;
        }

        return config.ClassJobConfigs.First(entry => entry.ClassJobId == classJob.RowId);
    }

    public ActionConfigListItem() {
        checkbox = new CheckboxNode();
        checkbox.AttachNode(this);

        icon = new IconImageNode();
        icon.AttachNode(this);

        text = new TextNode();
        text.AttachNode(this);

        numericInput = new NumericInputNode();
        numericInput.AttachNode(this);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        checkbox.Size = new Vector2(Height, Height);
        checkbox.Position = new Vector2(0.0f, 0.0f);

        icon.Size = new Vector2(Height, Height);
        icon.Position = new Vector2(checkbox.Bounds.Right + 4.0f, 0.0f);

        numericInput.Size = new Vector2(125.0f, Height);
        numericInput.Position = new Vector2(Width - 125.0f - 4.0f, 0.0f);

        text.Size = new Vector2(Width - icon.Bounds.Right - 4.0f - numericInput.Width, Height);
        text.Position = new Vector2(icon.Bounds.Right + 4.0f, 0.0f);
    }

    private readonly CheckboxNode checkbox;
    private readonly IconImageNode icon;
    private readonly TextNode text;
    private readonly NumericInputNode numericInput;
}
