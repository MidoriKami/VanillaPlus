using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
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
    private Regex? searchRegex;

    private ModuleInfoNode? moduleInfoNode;

    private BrowserSelectedTab selectedTab = BrowserSelectedTab.All;
    private BrowserSelectedCategory selectedCategory = BrowserSelectedCategory.All;

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        base.OnSetup(addon, atkValueSpan);

        System.ModificationManager.OnModificationStateChanged += OnModificationStateChanged;

        NativeUiBuilder.Create(ContentSize, ContentStartPosition, builder => builder
            .BuildAction(BuildSearchBar)
            .Spacer(5.0f)
            .BuildAction(BuildMainSplit)
        ).AttachNode(this);
    }

    protected override unsafe void OnUpdate(AtkUnitBase* addon) {
        base.OnUpdate(addon);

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

        System.ModificationManager.OnModificationStateChanged -= OnModificationStateChanged;

        textInputNode = null;
        listNode = null;
        searchRegex = null;
        moduleInfoNode = null;

        selectedTab = BrowserSelectedTab.All;
        selectedCategory = BrowserSelectedCategory.All;
    }

    private void BuildSearchBar(NodeBuilder builder) {
        builder.RatioSplit([0.98f, 0.02f],
            ratioConfigure => {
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
        obj.RatioSplit([0.35f, 0.65f], ratioConfigure => {
                ratioConfigure.FitContents = false;
                ratioConfigure.LayoutFill = LayoutFill.Both;
            },
            BuildModificationSelection,
            BuildModificationInfo);
    }

    private void BuildModificationSelection(NodeBuilder leftSplit) {
        leftSplit.TabBar(tabBuilder => tabBuilder
            .AddTab(Strings.ModificationBrowser_TabAll, OnTabAllClicked)
            .AddTab(Strings.ModificationBrowser_TabEnabled, OnTabEnabledClicked)
            .AddTab(Strings.ModificationBrowser_TabDisabled, OnTabDisabledClicked)
        )
        .TabBar(tabBuilder => tabBuilder
            .AddTab(Strings.ModificationBrowser_TabAll, OnTabCategoryAllClicked)
            .AddTab(Strings.ModificationBrowser_CategoryWindow, OnTabCategoryWindowClicked, Strings.ModificationBrowser_CategoryWindowTooltip)
            .AddTab(Strings.ModificationBrowser_CategoryUi, OnTabCategoryUiClicked, Strings.ModificationBrowser_CategoryUiTooltip)
            .AddTab(Strings.ModificationBrowser_CategoryBehavior, OnTabCategoryBehaviorClicked, Strings.ModificationBrowser_CategoryBehaviorTooltip)
        )
        .Spacer(10.0f)
        .List(GetModifications(), OnModificationSelected, out listNode, configureList => {
            configureList.SelectOnNavigation = true;
        });
    }

    private void BuildModificationInfo(NodeBuilder rightSplit) {
        rightSplit.AddNode(moduleInfoNode = new ModuleInfoNode());
    }

    private void OnModificationSelected(LoadedModification selectedModification) {
        moduleInfoNode?.SetModification(selectedModification);
    }

    private void OnModificationStateChanged() {
        RefreshModificationState();
    }

    private void OnTabAllClicked() {
        selectedTab = BrowserSelectedTab.All;
        RefreshModificationList();
    }

    private void OnTabEnabledClicked() {
        selectedTab = BrowserSelectedTab.Enabled;
        RefreshModificationList();
    }

    private void OnTabDisabledClicked() {
        selectedTab = BrowserSelectedTab.Disabled;
        RefreshModificationList();
    }

    private void OnTabCategoryAllClicked() {
        selectedCategory = BrowserSelectedCategory.All;
        RefreshModificationList();
    }

    private void OnTabCategoryWindowClicked() {
        selectedCategory = BrowserSelectedCategory.Window;
        RefreshModificationList();
    }

    private void OnTabCategoryUiClicked() {
        selectedCategory = BrowserSelectedCategory.Ui;
        RefreshModificationList();
    }

    private void OnTabCategoryBehaviorClicked() {
        selectedCategory = BrowserSelectedCategory.Behavior;
        RefreshModificationList();
    }

    private void RefreshModificationList() {
        var modifications = GetModifications();
        listNode?.Options = modifications;
        listNode?.ResetScroll();
        listNode?.ClearSelection();
        moduleInfoNode?.SetModification(null);
    }

    private void OnSearchInputReceived(ReadOnlySeString input) {
        var searchText = input.ToString();
        try {
            searchRegex = new Regex(searchText, RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
            listNode?.Options = GetModifications();
            listNode?.ResetScroll();

            if (System.SystemConfig.PersistSearch) {
                System.SystemConfig.CurrentSearch = searchText;
                System.SystemConfig.Save();
            }
        }
        catch (RegexParseException) {
            searchRegex = null;
        }
    }

    private List<LoadedModification> GetModifications() => [
        .. System.ModificationManager.LoadedModifications
            .Where(ShouldShowByLoadedState)
            .Where(ShouldShowByCategory)
            .Where(loadedModification => searchRegex is null || loadedModification.Modification.ModificationInfo.IsMatch(searchRegex))
            .OrderByDescending(loadedModification => loadedModification.Modification.ModificationInfo.Type is ModificationType.Debug)
            .ThenBy(loadedModification => {
                var isSeasonalGameMod = loadedModification.Modification.ModificationInfo.Type is ModificationType.Seasonal;
                return DateTime.Now.IsSeasonalEvent ? !isSeasonalGameMod : isSeasonalGameMod;
            })
            .ThenBy(loadedModification => loadedModification.Modification.ModificationInfo.DisplayName, StringComparer.OrdinalIgnoreCase),
    ];

    private bool ShouldShowByCategory(LoadedModification loadedModification) => selectedCategory switch {
        BrowserSelectedCategory.All
            => true,

        BrowserSelectedCategory.Window when loadedModification is {
            Modification.ModificationInfo.Type: ModificationType.NewWindow or ModificationType.NewOverlay or ModificationType.Seasonal,
        } => true,

        BrowserSelectedCategory.Ui when loadedModification is {
            Modification.ModificationInfo.Type: ModificationType.UserInterface or ModificationType.Seasonal,
        } => true,

        BrowserSelectedCategory.Behavior when loadedModification is {
            Modification.ModificationInfo.Type: ModificationType.GameBehavior or ModificationType.Seasonal,
        } => true,

        _ => false,
    };

    private bool ShouldShowByLoadedState(LoadedModification loadedModification) => selectedTab switch {
        BrowserSelectedTab.All
            => true,

        BrowserSelectedTab.Enabled when loadedModification is {
            State: LoadedState.Enabled,
        } => true,

        BrowserSelectedTab.Disabled when loadedModification is {
            State: LoadedState.Disabled,
        } => true,

        _ => false,
    };

    private void RefreshModificationState() {
        listNode?.Update();
        moduleInfoNode?.RefreshModificationState();
    }
}
