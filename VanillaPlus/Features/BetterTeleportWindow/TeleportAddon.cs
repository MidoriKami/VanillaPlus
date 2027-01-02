using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using Dalamud.Game.ClientState.Aetherytes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using Lumina.Text.ReadOnly;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Features.BetterTeleportWindow;

public class TeleportAddon(BetterTeleportWindowConfig config) : NativeAddon {

    private List<ListButtonNode> regionNodes = [];
    private List<ListButtonNode> premadeNodes = [];

    private ListMode currentMode = ListMode.All;
    private uint currentRegionId;

    private ListNode<IAetheryteEntry, TeleportListItemNode>? teleportOptions;
    private TeleportPreviewNode? mapPreviewNode;
    private SearchInputNode? searchInputNode;

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        base.OnSetup(addon, atkValueSpan);

        SetWindowSize(new Vector2(600.0f, 693.0f));

        NativeUiBuilder.Create(ContentSize, ContentStartPosition, builder => builder
            .RatioSplit([0.4f, 0.6f],
                configure: ratioConfigure => ratioConfigure.LayoutFill = LayoutFill.Both,
                BuildAreaSelect,
                BuildTeleportList))
            .AttachNode(this);

        mapPreviewNode = new TeleportPreviewNode {
            Size = new Vector2(350.0f, 350.0f),
            Position = new Vector2(Size.X + 12.0f, 2.0f),
        };
        mapPreviewNode.AttachNode(this);

        new TeleportHeaderNode {
            Size = new Vector2(ContentSize.X, 28.0f),
        }.AttachNode(this);

        currentMode = config.LastListMode;
        OnSearchUpdated(string.Empty);

        if (searchInputNode is not null) {
            addon->FocusNode = searchInputNode;
        }

        if (config.AutoFocusSearch) {
            searchInputNode?.SetFocus();
        }
    }

    protected override unsafe void OnHide(AtkUnitBase* addon) {
        base.OnHide(addon);

        AgentTeleport.Instance()->Hide();
    }

    protected override unsafe void OnFinalize(AtkUnitBase* addon) {
        base.OnFinalize(addon);

        teleportOptions = null;
        mapPreviewNode = null;
        searchInputNode = null;

        premadeNodes.Clear();
        regionNodes.Clear();
    }

    private void BuildAreaSelect(NodeBuilder nodeBuilder) => nodeBuilder
        .VerticalList(builder => builder
            .AddNode(premadeNodes = GetPremadeNodes())
            .Spacer(6.0f)
            .Separator()
            .Spacer(6.0f)
            .Scrolling(scrolling => scrolling
                .AddNode(regionNodes = GetRegionNodes())));

    private void BuildTeleportList(NodeBuilder nodeBuilder) => nodeBuilder
        .RatioSplit([0.925f, 0.075f],
            configure: ratioConfigure => {
                ratioConfigure.ShowSeparators = false;
            },
            search => search
                .Search(OnSearchUpdated, out searchInputNode, string.Empty, configure => {
                    configure.OnInputComplete += _ => {
                        teleportOptions?.Options.FirstOrDefault()?.Teleport();
                    };
                }),
            persist => persist
                .Checkbox(
                string.Empty, config.AutoFocusSearch, newValue => {
                    config.AutoFocusSearch = newValue;
                    config.Save();
                }, checkbox => checkbox.TextTooltip = Strings.BetterTeleportWindow_TooltipAutoFocus))
        .Spacer(10.0f)
        .List([.. IAetheryteList.Get()], SetPreviewImage, out teleportOptions, listConfigure => {
            listConfigure.ItemSpacing = 5.0f;
            listConfigure.SelectOnNavigation = true;
            listConfigure.OnOptionConfirmed = entry => entry.Teleport();
        });

    private void OnSearchUpdated(ReadOnlySeString searchString) {
        var regex = searchString.AsRegex();

        teleportOptions?.Options = currentMode switch {
            ListMode.All => [.. IAetheryteList.Get().Where(entry =>  IsMatch(entry, regex))],
            ListMode.Region => [.. IAetheryteList.Get().Where(entry => entry.RegionId == currentRegionId && IsMatch(entry, regex))],
            ListMode.Cities => [.. IAetheryteList.Get().Where(entry => entry.AetheryteData.ValueNullable?.AethernetGroup is not 0 && IsMatch(entry, regex))],
            ListMode.Favorites => [.. IAetheryteList.Get().Where(entry => config.FavoriteAetherytes.Contains(entry.AetheryteId) && IsMatch(entry, regex))],
            _ => [.. IAetheryteList.Get().Where(entry => IsMatch(entry, regex))],
        };

        SetPreviewImage(teleportOptions?.Options.FirstOrDefault());
    }

    public void SetPreviewImage(IAetheryteEntry? entry)
        => mapPreviewNode?.SetPreviewImage(entry);

    private List<ListButtonNode> GetPremadeNodes() {
        List<ListButtonNode> nodeList = [];

        foreach (var premadeOption in (List<ListMode>) [ ListMode.All, ListMode.Cities, ListMode.Favorites ]) {
            var newSelectableOption = new ListButtonNode {
                Height = 24.0f,
                IsSelected = premadeOption == config.LastListMode,
                String = premadeOption.Description,
                OnClick = () => OnPremadeOptionClicked(premadeOption),
            };

            nodeList.Add(newSelectableOption);
        }

        return nodeList;
    }

    private void OnPremadeOptionClicked(ListMode premadeOption) {
        UnselectAllEntries();

        premadeNodes.FirstOrDefault(node => node.String == premadeOption.Description)?.IsSelected = true;

        currentMode = premadeOption;
        config.LastListMode = currentMode;
        config.Save();

        teleportOptions?.ResetScroll();

        searchInputNode?.String = string.Empty;
        OnSearchUpdated(string.Empty);
    }

    private List<ListButtonNode> GetRegionNodes() {
        var nodes = IAetheryteList.Get()
            .DistinctBy(entry => entry.RegionId)
            .Select(entry => new ListButtonNode {
                Height = 24.0f,
                String = entry.RegionName,
                OnClick = () => OnRegionEntryClicked(entry),
            })
            .ToList();

        return [.. nodes];
    }

    private void OnRegionEntryClicked(IAetheryteEntry entry) {
        if (entry.RegionId is 0) return;

        UnselectAllEntries();

        regionNodes.FirstOrDefault(node => node.String == entry.RegionName)?.IsSelected = true;

        currentMode = ListMode.Region;
        currentRegionId = entry.RegionId;

        teleportOptions?.ResetScroll();

        searchInputNode?.String = string.Empty;
        OnSearchUpdated(string.Empty);
    }

    private void UnselectAllEntries() {
        foreach (var node in teleportOptions?.OptionNodes ?? []) {
            node.IsSelected = false;
        }

        foreach (var node in premadeNodes) {
            node.IsSelected = false;
        }

        foreach (var node in regionNodes) {
            node.IsSelected = false;
        }
    }

    private bool IsMatch(IAetheryteEntry entry, Regex search) {
        if (search.IsMatch(entry.AetheryteName.ToString())) return true;
        if (search.IsMatch(entry.PlaceName.ToString())) return true;

        if (config.CustomNames.TryGetValue(entry.AetheryteId, out var customName) && search.IsMatch(customName)) return true;

        return false;
    }
}
