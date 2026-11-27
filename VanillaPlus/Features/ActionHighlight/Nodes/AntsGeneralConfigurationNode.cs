using System;
using System.Numerics;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.ComponentNode;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Features.ActionHighlight.Nodes;

/// <summary>
/// Node used for displaying general configuration options for <see cref="ActionHighlight"/>.
/// </summary>
public class AntsGeneralConfigurationNode : ResNode {

    public AntsGeneralConfigurationNode() {
        if (ActionHighlight.Config is null) throw new Exception("Config is invalid somehow");

        settingsListNode = new TabbedVerticalListNode {
            FirstItemSpacing = 16.0f,
            ItemSpacing = 5.0f,
            InitialTabbedNodes = [
                new TabbedListEntry(1, new CategoryTextNode {
                    String = Strings.CurrencyWarning_CategoryGeneral,
                }),
                new TabbedListEntry(2, [
                    new CheckboxNode {
                        IsChecked = ActionHighlight.Config.ShowOnlyInCombat,
                        OnChecked = value => {
                            ActionHighlight.Config.ShowOnlyInCombat = value;
                            ActionHighlight.Config.Save();
                        },
                        Size = new Vector2(300.0f, 24.0f),
                        String = Strings.ActionHighlight_ShowInCombat,
                    },
                    new CheckboxNode {
                        IsChecked = ActionHighlight.Config.AntOnlyOnFinalStack,
                        OnChecked = value => {
                            ActionHighlight.Config.AntOnlyOnFinalStack = value;
                            ActionHighlight.Config.Save();
                        },
                        Size = new Vector2(300.0f, 24.0f),
                        String = Strings.ActionHighlight_AntOnlyOnFinalStack,
                    },
                    new CheckboxNode {
                        IsChecked = ActionHighlight.Config.ShowOnlyUsableActions,
                        OnChecked = value => {
                            ActionHighlight.Config.ShowOnlyUsableActions = value;
                            ActionHighlight.Config.Save();
                        },
                        Size = new Vector2(300.0f, 24.0f),
                        String = Strings.ActionHighlight_ShowOnlyUsableActions,
                    },
                    new CheckboxNode {
                        IsChecked = ActionHighlight.Config.UseGlocalPreAntMs,
                        OnChecked = value => {
                            ActionHighlight.Config.UseGlocalPreAntMs = value;
                            ActionHighlight.Config.Save();
                        },
                        Size = new Vector2(300.0f, 24.0f),
                        String = Strings.ActionHighlight_UseGlobalPreAntMs,
                    },
                ]),
                new TabbedListEntry(0, new ResNode()),
                new TabbedListEntry(1, new CategoryTextNode {
                    String = Strings.ActionHighlight_GlobalPreAntTimeMs,
                }),
                new TabbedListEntry(2, new NumericInputNode {
                    Value = ActionHighlight.Config.PreAntTimeMs,
                    OnValueUpdate = newValue => {
                        ActionHighlight.Config.PreAntTimeMs = newValue;
                        ActionHighlight.Config.Save();
                    },
                    Size = new Vector2(100.0f, 24.0f),
                }),
            ],
        };
        settingsListNode.AttachNode(this);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        settingsListNode.Size = Size;
    }

    private readonly TabbedVerticalListNode settingsListNode;
}
