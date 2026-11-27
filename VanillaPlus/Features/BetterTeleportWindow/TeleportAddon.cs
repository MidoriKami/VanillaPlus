using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using Dalamud.Game.ClientState.Aetherytes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Primitives.NativeAddon;
using KamiToolKit.Core.Primitives.NodeBase;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes.Simplified;
using Lumina.Text.ReadOnly;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.ComponentNode;
using KamiToolKit.UI.Nodes.Layout;
using KamiToolKit.UI.Nodes.Parts;

namespace VanillaPlus.Features.BetterTeleportWindow;

public class TeleportAddon(BetterTeleportWindowConfig config) : NativeAddon {

    private TextInputNode? textInputNode;

    private SimpleImageNode? mapBackgroundNode;
    private SimpleImageNode? mapPreviewNode;
    private TextNineGridNode? mapLabelNode;
    private CircleButtonNode? ticketConfigButton;
    private CounterNode? gilCounter;
    private CounterNode? ticketCounter;

    private ListMode currentMode = ListMode.All;
    private uint currentRegionId;

    private ListNode<IAetheryteEntry, TeleportListItemNode>? listNode;
    private readonly List<SelectableNode> selectableNodes = [];

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        base.OnSetup(addon, atkValueSpan);

        const float itemSpacing = 5.0f;

        SetWindowSize(new Vector2(600.0f, 693.0f));

        AddNode(new HorizontalListNode { // Main Container
            Size = ContentSize,
            Position = ContentStartPosition,
            FitHeight = true,
            FirstItemSpacing = itemSpacing,
            InitialNodes = [
                new VerticalListNode { // Premade options + Region Lists
                    Width = ContentSize.X * 2.0f / 5.0f - itemSpacing,
                    StretchWidth = true,
                    ItemSpacing = itemSpacing,
                    InitialNodes = [
                        new VerticalListNode { // Premade Options
                            FitContents = true,
                            StretchWidth = true,
                            InitialNodes = GetPremadeNodes(),
                        },
                        new HorizontalLineNode { Height = 2.0f },
                        new VerticalListNode { // Regions
                            FitContents = true,
                            StretchWidth = true,
                            ItemSpacing = itemSpacing / 2.0f,
                            InitialNodes = GetRegionNodes(),
                        },
                    ],
                },
                new VerticalLineNode { Width = 2.0f },
                new VerticalListNode { // Searchbar + Results
                    Width = ContentSize.X * 3.0f / 5.0f - itemSpacing,
                    ItemSpacing = itemSpacing,
                    StretchWidth = true,
                    InitialNodes = [
                        new HorizontalListNode { // Search Container
                            Height = 28.0f,
                            FitHeight = true,
                            InitialNodes = [
                                textInputNode = new TextInputNode { // Search
                                    Width = 317.0f,
                                    OnInputReceived = OnSearchBoxInputReceived,
                                    OnInputComplete = OnSearchBoxReturnPressed,
                                    PlaceholderString = Strings.SearchPlaceholder,
                                    AutoSelectAll = true,
                                },
                                new CheckboxNode {
                                    Size = new Vector2(28.0f, 28.0f),
                                    IsChecked = config.AutoFocusSearch,
                                    TextTooltip = Strings.BetterTeleportWindow_TooltipAutoFocus,
                                    OnChecked = newValue => {
                                        config.AutoFocusSearch = newValue;
                                        config.Save();
                                    },
                                },
                            ],
                        },
                        listNode = new ListNode<IAetheryteEntry, TeleportListItemNode> { // Results
                            Height = ContentSize.Y - 28.0f - itemSpacing * 2.0f,
                            ItemSpacing = itemSpacing * 1.5f,
                            Options = [ .. IAetheryteList.Get() ],
                        },
                    ],
                },
            ],
        });

        mapBackgroundNode = new ColorImageNode {
            Size = new Vector2(350.0f, 350.0f),
            Position = new Vector2(Size.X + 24.0f, 0.0f),
            FitTexture = true,
            IsVisible = false,
            Color = new Vector4(231.0f, 219.0f, 181.0f, 255.0f) / 255.0f,
        };
        mapBackgroundNode.AttachNode(this);

        mapPreviewNode = new SimpleImageNode {
            Size = new Vector2(350.0f, 350.0f),
            Position = new Vector2(Size.X + 24.0f, 0.0f),
            TextureSize = new Vector2(2048.0f, 2048.0f),
            TextureCoordinates = new Vector2(0.0f, 0.0f),
            FitTexture = true,
            IsVisible = false,
        };
        mapPreviewNode.AttachNode(this);

        mapLabelNode = new TextNineGridNode {
            Size = new Vector2(350.0f, 32.0f),
            Position = mapPreviewNode.Position,
            IsVisible = false,
            AlignmentType = AlignmentType.Center,
            FontSize = 24,
        };
        mapLabelNode.AttachNode(this);

        ticketConfigButton = new CircleButtonNode {
            Size = new Vector2(28.0f, 28.0f),
            Position = new Vector2(ContentSize.X - 36.0f, 6.0f),
            Icon = CircleButtonIcon.GearCog,
            TextTooltip = IDataManager.Get().GetAddonText(8515), // "Open Teleport Settings"
            OnClick = () => AgentTeleport.Instance()->AgentInterface.SendCommand(2, [3, 0, 0]),
        };
        ticketConfigButton.AttachNode(this);

        gilCounter = new CounterNode {
            Size = new Vector2(100.0f, 24.0f),
            Position = new Vector2(200.0f, 12.0f),
            Scale = new Vector2(0.75f, 0.75f),
            TextAlignment = AlignmentType.Right,
            Font = CounterFont.Emj,
        };
        gilCounter.AttachNode(this);

        new IconImageNode {
            Size = new Vector2(24.0f, 24.0f),
            Position = new Vector2(gilCounter.Bounds.Right - 24.0f, 8.0f),
            IconId = 65002, // Gil
            FitTexture = true,
            TextTooltip = IDataManager.Get().GetAddonText(830), // Gil
        }.AttachNode(this);

        ticketCounter = new CounterNode {
            Size = new Vector2(50.0f, 24.0f),
            Position = new Vector2(375.0f, 12.0f),
            Scale = new Vector2(0.75f, 0.75f),
            Font = CounterFont.Emj,
        };
        ticketCounter.AttachNode(this);

        new IconImageNode {
            Size = new Vector2(24.0f, 24.0f),
            Position = new Vector2(ticketCounter.Bounds.Right - 8.0f, 8.0f),
            IconId = 25918, // Aetheryte Ticket.
            FitTexture = true,
            TextTooltip = IDataManager.Get().GetAddonText(9297),
        }.AttachNode(this);

        currentMode = config.LastListMode;
        OnSearchBoxInputReceived(string.Empty);

        if (config.AutoFocusSearch) {
            textInputNode?.SetFocus();
        }
    }

    protected override unsafe void OnUpdate(AtkUnitBase* addon) {
        base.OnUpdate(addon);

        gilCounter?.Number = (int) InventoryManager.Instance()->GetGil();
        ticketCounter?.Number = InventoryManager.Instance()->GetInventoryItemCount(7569);
    }

    private void OnSearchBoxReturnPressed(ReadOnlySeString obj)
        => listNode?.Options.FirstOrDefault()?.Teleport();

    public unsafe void SetPreviewImage(IAetheryteEntry? entry) {
        if (entry is null) return;
        if (mapPreviewNode is null) return;

        mapBackgroundNode?.IsVisible = true;

        // This doesn't like having the old texture unloaded, or the path themed, so we will load it directly.
        mapPreviewNode.PartsList[0]->UldAsset->AtkTexture.LoadTexture(entry.MapTexturePath);
        mapPreviewNode.IsVisible = true;

        mapLabelNode?.String = entry.PlaceName;
        mapLabelNode?.IsVisible = true;
    }

    private void ClearPreviewImage() {
        mapBackgroundNode?.IsVisible = false;
        mapPreviewNode?.IsVisible = false;
        mapLabelNode?.IsVisible = false;
    }

    private List<NodeBase> GetPremadeNodes() {
        List<NodeBase> nodeList = [];

        foreach (var premadeOption in (List<ListMode>) [ ListMode.All, ListMode.Cities, ListMode.Favorites ]) {
            var newSelectableOption = new SelectableTextNode {
                Height = 24.0f,
                IsSelected = premadeOption == config.LastListMode,
                String = premadeOption.Description,
                OnClick = node => OnPremadeOptionClicked(node, premadeOption),
            };
            selectableNodes.Add(newSelectableOption);
            nodeList.Add(newSelectableOption);
        }

        return nodeList;
    }

    private void OnPremadeOptionClicked(SelectableNode targetNode, ListMode premadeOption) {
        foreach (var node in selectableNodes) {
            node.IsSelected = false;
        }

        targetNode.IsSelected = true;
        currentMode = premadeOption;
        config.LastListMode = currentMode;
        config.Save();

        OnSearchBoxInputReceived(string.Empty);
        textInputNode?.ClearFocus();
        textInputNode?.String = string.Empty;
    }

    private List<NodeBase> GetRegionNodes() {
        var regionNodes = IAetheryteList.Get()
            .DistinctBy(entry => entry.RegionId)
            .Select(entry => new SelectableTextNode {
                Height = 24.0f,
                String = entry.RegionName,
                OnClick = thisNode => OnRegionEntryClicked(thisNode, entry.RegionId),
            })
            .ToList();

        selectableNodes.AddRange(regionNodes);

        return [.. regionNodes];
    }

    private void OnRegionEntryClicked(SelectableNode targetNode, uint regionId) {
        if (regionId is 0) return;

        foreach (var node in selectableNodes) {
            node.IsSelected = false;
        }

        targetNode.IsSelected = true;

        currentMode = ListMode.Region;
        currentRegionId = regionId;

        listNode?.ResetScroll();

        textInputNode?.String = string.Empty;
        OnSearchBoxInputReceived(string.Empty);
    }

    private void OnSearchBoxInputReceived(ReadOnlySeString searchString) {
        listNode?.Options = currentMode switch {
            ListMode.All => [.. IAetheryteList.Get().Where(entry => IsMatch(entry, searchString))],
            ListMode.Region => [.. IAetheryteList.Get().Where(entry => entry.RegionId == currentRegionId && IsMatch(entry, searchString))],
            ListMode.Cities => [.. IAetheryteList.Get().Where(entry => entry.AetheryteData.ValueNullable?.AethernetGroup is not 0 && IsMatch(entry, searchString))],
            ListMode.Favorites => [.. IAetheryteList.Get().Where(entry => config.FavoriteAetherytes.Contains(entry.AetheryteId) && IsMatch(entry, searchString))],
            _ => [.. IAetheryteList.Get().Where(entry => IsMatch(entry, searchString))],
        };

        if (listNode?.Options.Count > 0) {
            SetPreviewImage(listNode?.Options.FirstOrDefault());
        }
        else {
            ClearPreviewImage();
        }
    }

    protected override unsafe void OnHide(AtkUnitBase* addon) {
        base.OnHide(addon);

        AgentTeleport.Instance()->Hide();
    }

    private bool IsMatch(IAetheryteEntry entry, ReadOnlySeString searchString) {
        var regex = new Regex(searchString.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        if (regex.IsMatch(entry.AetheryteName.ToString())) return true;
        if (regex.IsMatch(entry.PlaceName.ToString())) return true;

        if (config.CustomNames.TryGetValue(entry.AetheryteId, out var customName) && regex.IsMatch(customName)) return true;

        return false;
    }
}
