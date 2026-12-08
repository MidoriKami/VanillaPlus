using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Controls.Search;
using KamiToolKit.Core.Enums;
using KamiToolKit.Data.ListItemNodes;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using Lumina.Data.Parsing.Uld;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.GearsetRedirect;

public class GearsetRedirect : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_GearsetRedirect,
        Description = Strings.ModificationDescription_GearsetRedirect,
        Type = ModificationType.GameBehavior,
        Authors = ["MidoriKami"],
    };

    private Hook<RaptureGearsetModule.Delegates.EquipGearset>? gearsetChangedHook;
    private GearsetRedirectConfig? config;

    private ListNode<int, GearsetListItemNode>? gearsetListNode;
    private TextButtonNode? removeButtonNode;
    private GearsetRedirectionEntry? selectedGearsetEntry;

    private CenteredIconNode? backgroundImageNode;
    private TextNode? selectionPromptNode;
    private TextNode? gearsetNameTextNode;
    private VerticalListNode? gearsetConfigContainerNode;
    private ListNode<RedirectionConfig, RedirectionEntryListItemNode>? redirectionsListNode;
    private TextButtonNode? removeRedirectionButtonNode;
    private RedirectionConfig? selectedRedirectionConfig;

    public override async Task OnEnableAsync() {
        config = await GearsetRedirectConfig.Load();

        unsafe {
            gearsetChangedHook = IGameInteropProvider.Get()
                .HookFromAddress<RaptureGearsetModule.Delegates.EquipGearset>(
                    RaptureGearsetModule.Addresses.EquipGearset.Value,
                    OnGearsetChanged
                );
        }

        await gearsetChangedHook.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await gearsetChangedHook.DisposeAsync();
        gearsetChangedHook = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .RatioSplit([0.4f, 0.6f],
            configure => configure.LayoutFill = LayoutFill.Both,
            BuildGearsetListSection,
            BuildGearsetConfigSection);

    public override void UnloadConfigUi() {
        gearsetListNode = null;
        removeButtonNode = null;
        selectedGearsetEntry = null;
        backgroundImageNode = null;
        selectionPromptNode = null;
        gearsetNameTextNode = null;
        gearsetConfigContainerNode = null;
        redirectionsListNode = null;
        removeRedirectionButtonNode = null;
        selectedRedirectionConfig = null;
    }

    private void BuildGearsetListSection(NodeBuilder leftSplit) => leftSplit
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.GearsetRedirect_ConfigTitle, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .AddNode(new TextButtonNode {
                Size = new Vector2(100.0f, 24.0f),
                TextId = 302,
                SheetType = NodeData.SheetType.Addon,
                OnClick = OnAddClicked,
            })
            .AddNode(removeButtonNode = new TextButtonNode {
                Size = new Vector2(100.0f, 24.0f),
                TextId = 85,
                SheetType = NodeData.SheetType.Addon,
                OnClick = OnRemoveClicked,
                IsEnabled = false,
            })
            .Spacer(6.0f)
            .List(GetGearsetEntries(), gearsetId => OnGearsetSelected(gearsetId), out gearsetListNode, listConfigure => {
                listConfigure.ItemSpacing = 2.0f;
            }),
        listConfigure => listConfigure.ItemSpacing = 6.0f);

    private void BuildGearsetConfigSection(NodeBuilder rightSplit) => rightSplit
        .Spacer(10.0f)
        .FittedContent(configBuilder => configBuilder
            .TextWarningFilled(Strings.SelectionPrompt, out selectionPromptNode)
            .AddNode(backgroundImageNode = new CenteredIconNode {
                Alpha = 0.1f,
                IsVisible = false,
            })
            .VerticalList(layoutBuilder => layoutBuilder
                .AddNode(gearsetNameTextNode = new TextNode {
                    String = "Placeholder",
                    AlignmentType = AlignmentType.Center,
                    TextFlags = TextFlags.Ellipsis,
                    FontSize = 28,
                })
                .Spacer(6.0f)
                .Separator()
                .Spacer(6.0f)
                .List([], OnRedirectionSelected, out redirectionsListNode, listConfigure => {
                    listConfigure.ItemSpacing = 4.0f;
                })
                .RatioSplit([0.5f, 0.5f],
                    ratioConfigure => ratioConfigure.ShowSeparators = false,
                    left => left.TextButton(string.Empty, OnAddRedirectionClicked, configure => {
                        configure.TextId = 302;
                        configure.SheetType = NodeData.SheetType.Addon;
                    }),
                    right => right.TextButton(string.Empty, OnRemoveRedirectionClicked, configure => {
                    configure.TextId = 85;
                    configure.SheetType = NodeData.SheetType.Addon;
                })),
            out gearsetConfigContainerNode, layoutConfigure => {
                layoutConfigure.FirstItemSpacing = 8.0f;
                layoutConfigure.ItemSpacing = 4.0f;
                layoutConfigure.StretchWidth = true;
                layoutConfigure.IsVisible = false;
            }));

    private unsafe List<int> GetGearsetEntries() {
        if (config is null) return [];
        if (!IClientState.Get().IsLoggedIn) return [];

        return [
            .. config.GearsetEntries
                .Where(entry => RaptureGearsetModule.Instance()->GetGearset(entry.TargetGearsetId) is not null)
                .Select(entry => entry.TargetGearsetId),
        ];
    }

    private void OnGearsetSelected(int? gearsetId) {
        selectedGearsetEntry = gearsetId is null
            ? null
            : config?.GearsetEntries.FirstOrDefault(entry => entry.TargetGearsetId == gearsetId.Value);

        removeButtonNode?.IsEnabled = selectedGearsetEntry is not null;

        if (selectedGearsetEntry is null) {
            selectionPromptNode?.IsVisible = true;
            backgroundImageNode?.IsVisible = false;
            gearsetConfigContainerNode?.IsVisible = false;

            redirectionsListNode?.Options = [];
            redirectionsListNode?.ClearSelection();

            selectedRedirectionConfig = null;
            removeRedirectionButtonNode?.IsEnabled = false;
            return;
        }

        unsafe {
            var gearsetInfo = RaptureGearsetModule.Instance()->GetGearset(selectedGearsetEntry.TargetGearsetId);
            if (gearsetInfo is null) {
                OnGearsetSelected(null);
                return;
            }

            gearsetNameTextNode?.String = gearsetInfo->NameString;
            backgroundImageNode?.IconId = (uint) (62000 + gearsetInfo->ClassJob);
        }

        selectionPromptNode?.IsVisible = false;
        backgroundImageNode?.IsVisible = true;
        gearsetConfigContainerNode?.IsVisible = true;

        redirectionsListNode?.Options = selectedGearsetEntry.Redirections;
        redirectionsListNode?.ClearSelection();

        selectedRedirectionConfig = null;
        removeRedirectionButtonNode?.IsEnabled = false;
    }

    private void OnRemoveClicked() {
        if (selectedGearsetEntry is null) return;

        config?.GearsetEntries.Remove(selectedGearsetEntry);
        config?.Save();

        gearsetListNode?.Options = GetGearsetEntries();
        gearsetListNode?.ClearSelection();

        OnGearsetSelected(null);
    }

    private async void OnAddClicked() {
        try {
            if (config is null) return;
            if (!IClientState.Get().IsLoggedIn) return;

            var selections = await GearsetSearchAddon.ShowAsync(CancellationToken);
            if (selections is null) return;
            if (selections.Count is 0) return;

            foreach (var gearset in selections) {
                if (!config.GearsetEntries.Any(entry => entry.TargetGearsetId == gearset.Id)) {
                    config.GearsetEntries.Add(new GearsetRedirectionEntry {
                        TargetGearsetId = gearset.Id,
                        Redirections = [],
                    });
                }
            }
            await config.Save();

            await IFramework.Get().Run(() => {
                gearsetListNode?.Options = GetGearsetEntries();
            }, CancellationToken);
        }
        catch (Exception exception) {
            IPluginLog.Get().Error(exception, "Failed to add gearsets from gearset search.");
        }
    }

    private void OnRedirectionSelected(RedirectionConfig? redirection) {
        selectedRedirectionConfig = redirection;
        removeRedirectionButtonNode?.IsEnabled = selectedRedirectionConfig is not null;
    }

    private async void OnAddRedirectionClicked() {
        try {
            var newRedirection = await NewRedirectionAddon.ShowAsync(CancellationToken);
            if (newRedirection is null) return;

            if (CancellationToken.IsCancellationRequested) return;
            if (selectedGearsetEntry is null) return;

            selectedGearsetEntry.Redirections.Add(newRedirection);
            config?.Save();

            await IFramework.Get().Run(() => {
                redirectionsListNode?.Options = selectedGearsetEntry.Redirections;
            }, CancellationToken);
        }
        catch (Exception exception) {
            IPluginLog.Get().Error(exception, "Failed to create a gearset redirection.");
        }
    }

    private void OnRemoveRedirectionClicked() {
        if (selectedRedirectionConfig is null) return;
        if (selectedGearsetEntry is null) return;

        selectedGearsetEntry.Redirections.Remove(selectedRedirectionConfig);

        redirectionsListNode?.Options = selectedGearsetEntry.Redirections;
        redirectionsListNode?.ClearSelection();

        config?.Save();
    }

    private unsafe int OnGearsetChanged(RaptureGearsetModule* thisPtr, int gearsetId, byte glamourPlateId) {
        try {
            if (config?.GearsetEntries.FirstOrDefault(entry => entry.TargetGearsetId == gearsetId) is { } redirection) {
                var targetRedirection = redirection.Redirections.FirstOrDefault(info => IClientState.Get().TerritoryType == info.TerritoryType);
                if (targetRedirection is not null) {
                    gearsetId = targetRedirection.AlternateGearsetId;
                }
            }
        }
        catch (Exception e) {
            IPluginLog.Get().Exception(e);
        }

        return gearsetChangedHook!.Original(thisPtr, gearsetId, glamourPlateId);
    }
}
