using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Dalamud.Game.Text.SeStringHandling;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using Lumina.Text.ReadOnly;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using VanillaPlus.Native.Nodes;

namespace VanillaPlus.Native.Addons;

public class ModificationBrowserAddon : NativeAddon {

    private SearchInputNode? textInputNode;
    private ListNode<LoadedModification, FeatureListItem>? listNode;
    private DropDownNode<BrowserSelectedTab>? statusFilterNode;
    private Regex? searchRegex;

    private ModuleInfoNode? moduleInfoNode;

    private BrowserSelectedTab selectedTab = BrowserSelectedTab.All;
    private ModificationType? selectedType;

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        base.OnSetup(addon, atkValueSpan);

        System.ModificationManager.OnModificationStateChanged += RefreshModificationState;

        NativeUiBuilder.Create(ContentSize, ContentStartPosition, builder => builder
            .BuildAction(BuildSearchBar)
            .Spacer(5.0f)
            .BuildAction(BuildMainSplit)
        ).AttachNode(this);
    }

    protected override unsafe void OnUpdate(AtkUnitBase* addon) {
        base.OnUpdate(addon);

        if (moduleInfoNode?.TryMarkModificationSeen() is true) {
            System.SystemConfig.Save();
            listNode?.Update();
        }

        moduleInfoNode?.UpdateConfigUi();
    }

    protected override void OnPostTextSetup() {
        base.OnPostTextSetup();

        if (System.SystemConfig.PersistSearch && !System.SystemConfig.CurrentSearch.IsNullOrEmpty()) {
            textInputNode?.String = System.SystemConfig.CurrentSearch;
        }
    }

    protected override unsafe void OnFinalize(AtkUnitBase* addon) {
        base.OnFinalize(addon);

        System.ModificationManager.OnModificationStateChanged -= RefreshModificationState;

        textInputNode = null;
        listNode = null;
        statusFilterNode = null;
        searchRegex = null;
        moduleInfoNode = null;

        selectedTab = BrowserSelectedTab.All;
        selectedType = null;
    }

    private void BuildSearchBar(NodeBuilder builder) {
        builder.RatioSplit([0.98f, 0.02f],
            configure: ratioConfigure => {
                ratioConfigure.FitContents = false;
                ratioConfigure.ShowSeparators = false;
                ratioConfigure.LayoutFill = LayoutFill.Horizontal;
            },
            searchSplit => searchSplit
                .Search(OnSearchInputReceived, out textInputNode),
            checkboxSplit => checkboxSplit
                .Checkbox(string.Empty, System.SystemConfig.PersistSearch, newValue => {
                    System.SystemConfig.PersistSearch = newValue;
                    System.SystemConfig.Save();
                }, checkboxConfig => {
                    checkboxConfig.TextTooltip = Strings.ModificationBrowser_PersistSearchTooltip;
                }));
    }

    private void BuildMainSplit(NodeBuilder obj) {
        obj.RatioSplit([0.375f, 0.625f], configure: ratioConfigure => {
                ratioConfigure.FitContents = false;
                ratioConfigure.LayoutFill = LayoutFill.Both;
            },
            BuildModificationSelection,
            BuildModificationInfo);
    }

    private void BuildModificationSelection(NodeBuilder leftSplit) => leftSplit
        .RatioSplit([0.4f, 0.6f], configure: ratioConfigure => {
                ratioConfigure.ShowSeparators = false;
                ratioConfigure.LayoutFill = LayoutFill.Horizontal;
            },
            statusFilter => statusFilter
                .Combo(GetStatusFilterOptions(), selectedTab, OnTabFilterSelected, GetTabLabel, out statusFilterNode, configureCombo => {
                    configureCombo.GetSelectedLabelFunction = tab => GetFilterDropdownLabel(Strings.ModificationBrowser_FilterStatus, GetTabLabel(tab));
                    configureCombo.RefreshLabel();
                }),
            typeFilter => typeFilter
                .Combo([
                    ModificationType.Hidden,
                    .. Enum.GetValues<ModificationType>()
                        .Where(type => type is not (ModificationType.Debug or ModificationType.Hidden)),
                ], selectedType ?? ModificationType.Hidden, OnTypeFilterSelected, GetTypeLabel, configureCombo => {
                    configureCombo.MaxListOptions = 15;
                    configureCombo.GetSelectedLabelFunction = type => GetFilterDropdownLabel(Strings.ModificationBrowser_FilterCategory, GetTypeLabel(type));
                    configureCombo.RefreshLabel();
                }))
        .Spacer(5.0f)
        .List(GetModifications(), OnModificationSelected, out listNode, configureList => {
            configureList.SelectOnNavigation = true;
            configureList.ShowSeparators = true;
        });

    private void BuildModificationInfo(NodeBuilder rightSplit) {
        rightSplit.AddNode(moduleInfoNode = new ModuleInfoNode());
    }

    private void OnModificationSelected(LoadedModification selectedModification) {
        moduleInfoNode?.SetModification(selectedModification);
    }

    private static ReadOnlySeString GetFilterDropdownLabel(ReadOnlySeString filterType, ReadOnlySeString value) => new SeStringBuilder()
        .AddText(filterType.ToString())
        .AddText(": ")
        .AddText(value.ToString())
        .Build()
        .EncodeWithNullTerminator();

    private void OnTabFilterSelected(BrowserSelectedTab tab) {
        selectedTab = tab;
        RefreshModificationList();
    }

    private void OnTypeFilterSelected(ModificationType type) {
        selectedType = type is ModificationType.Hidden ? null : type;
        RefreshModificationList();
    }

    private static ReadOnlySeString GetTabLabel(BrowserSelectedTab tab) => tab switch {
        BrowserSelectedTab.Enabled => Strings.ModificationBrowser_TabEnabled,
        BrowserSelectedTab.Disabled => Strings.ModificationBrowser_TabDisabled,
        BrowserSelectedTab.Errored => Strings.ModificationBrowser_TabErrored,
        BrowserSelectedTab.Unseen => Strings.ModificationBrowser_TabUnseen,
        _ => Strings.ModificationBrowser_TabAll,
    };

    private static List<BrowserSelectedTab> GetStatusFilterOptions() => [
        .. Enum.GetValues<BrowserSelectedTab>()
            .Where(tab =>
                tab is not BrowserSelectedTab.Errored ||
                System.ModificationManager.LoadedModifications.Any(modification => modification.State.IsTrouble)
            ),
    ];

    private static ReadOnlySeString GetTypeLabel(ModificationType type)
        => type is ModificationType.Hidden ? Strings.ModificationBrowser_TabAll : type.Description;

    private void RefreshModificationList() {
        var modifications = GetModifications();
        listNode?.Options = modifications;
        listNode?.ResetScroll();
        listNode?.ClearSelection();
        moduleInfoNode?.SetModification(null);
    }

    private void OnSearchInputReceived(ReadOnlySeString input) {
        searchRegex = input.AsRegex();

        listNode?.Options = GetModifications();
        listNode?.ResetScroll();

        if (System.SystemConfig.PersistSearch) {
            System.SystemConfig.CurrentSearch = input.ToString();
            System.SystemConfig.Save();
        }
    }

    private List<LoadedModification> GetModifications() => [
        .. System.ModificationManager.LoadedModifications
            .Where(ShouldShowByLoadedState)
            .Where(ShouldShowByType)
            .Where(loadedModification => searchRegex is null || loadedModification.Modification.ModificationInfo.IsMatch(searchRegex))
            .OrderByDescending(loadedModification => loadedModification.Modification.ModificationInfo.Type is ModificationType.Debug)
            .ThenBy(loadedModification => {
                var isSeasonalGameMod = loadedModification.Modification.ModificationInfo.Type is ModificationType.Seasonal;
                return DateTime.Now.IsSeasonalEvent ? !isSeasonalGameMod : isSeasonalGameMod;
            })
            .ThenBy(loadedModification => loadedModification.Modification.ModificationInfo.DisplayName, StringComparer.OrdinalIgnoreCase),
    ];

    private bool ShouldShowByType(LoadedModification loadedModification)
        => selectedType is null || loadedModification.Modification.ModificationInfo.Type == selectedType;

    private bool ShouldShowByLoadedState(LoadedModification loadedModification) => selectedTab switch {
        BrowserSelectedTab.All
            => true,

        BrowserSelectedTab.Enabled when loadedModification is {
            State: LoadedState.Enabled,
        } => true,

        BrowserSelectedTab.Disabled when loadedModification is {
            State: LoadedState.Disabled,
        } => true,

        BrowserSelectedTab.Errored when loadedModification is {
            State.IsTrouble: true,
        } => true,

        BrowserSelectedTab.Unseen when !System.SystemConfig.ViewedModifications.Contains(loadedModification.ClassName)
            => true,

        _ => false,
    };

    private void RefreshModificationState() {
        var hasErroredModifications = System.ModificationManager.LoadedModifications.Any(modification => modification.State.IsTrouble);
        if (statusFilterNode is not null && statusFilterNode.Options.Contains(BrowserSelectedTab.Errored) != hasErroredModifications) {
            statusFilterNode.Options = GetStatusFilterOptions();
        }

        if (!hasErroredModifications && selectedTab is BrowserSelectedTab.Errored) {
            selectedTab = BrowserSelectedTab.All;
            statusFilterNode?.SetValueSilent(selectedTab);
            RefreshModificationList();
        }
        else {
            if (selectedTab is BrowserSelectedTab.Unseen) {
                listNode?.Options = GetModifications();
            }
            else {
                listNode?.Update();
            }
        }

        moduleInfoNode?.RefreshModificationState();
    }
}
