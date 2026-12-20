using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using Dalamud.Utility.Signatures;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.Interop;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Services.Controllers;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.BiggerListWindows;

public class BiggerListWindows : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_BiggerListWindows,
        Description = Strings.ModificationDescription_BiggerListWindows,
        Type = ModificationType.UserInterface,
        Authors = ["MidoriKami"],
    };

    private readonly HashSet<string> shopAddonNames = [
        "ShopExchangeItem", "Shop", "GrandCompanySupplyList", "InclusionShop", "SalvageItemSelector",
    ];

    private unsafe delegate void RebuildRendererNodesDelegate(AtkComponentList* thisPtr, short newNodeCount, uint categoryNodeId, uint rendererNodeId);

    [Signature("40 53 56 57 41 55 41 56 48 83 EC ?? 33 FF")]
    private RebuildRendererNodesDelegate? rebuildRendererNodes;

    private DynamicAddonController? addonController;
    private BiggerListWindowsConfig? config;

    public override async Task OnEnableAsync() {
        config = await BiggerListWindowsConfig.Load();

        await IGameInteropProvider.Get().InitializeFromAttributesAsync(this);

        unsafe {
            addonController = new DynamicAddonController {
                AddonNames = [..shopAddonNames],
                OnPreSetup = OnShopPreSetup,
                OnPostSetup = OnShopPostSetup,
                OnFinalize = OnShopFinalize,
            };
        }

        await addonController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await addonController.DisposeAsyncSafe();
        addonController = null;

        rebuildRendererNodes = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .InputIntRow(Strings.BiggerListWindows_AdditionalHeight, config?.AdditionalHeight ?? 300, 0, 4000, newValue => {
            config?.AdditionalHeight = newValue;
            config?.Save();
        })
        .Spacer(10.0f)
        .TextCentered(Strings.BiggerListWindows_ReopenRequired);

    private unsafe void OnShopPreSetup(AtkUnitBase* addon) {
        if (config is null) return;

        foreach (var listNode in GetShopList(addon)) {
            if (listNode.Value is null) continue;

            ResizeRenderNodeLists(listNode, (ushort)(listNode.Value->OwnerNode->AtkResNode.Height + config.AdditionalHeight));
        }
    }

    private unsafe void OnShopPostSetup(AtkUnitBase* addon) {
        if (config is null) return;

        foreach (var listNode in GetShopList(addon)) {
            if (listNode.Value is null) continue;

            var ownerNodeSize = listNode.Value->OwnerNode->AtkResNode.Size;
            listNode.Value->SetSize((ushort)ownerNodeSize.X, (ushort)(ownerNodeSize.Y + config.AdditionalHeight));
        }

        ApplyAdditionalEdits(addon, true);

        addon->Size += new Vector2(0.0f, config.AdditionalHeight);
    }

    private unsafe void OnShopFinalize(AtkUnitBase* addon) {
        if (config is null) return;

        foreach (var listNode in GetShopList(addon)) {
            if (listNode.Value is null) continue;

            var ownerNodeSize = listNode.Value->OwnerNode->AtkResNode.Size;
            listNode.Value->SetSize((ushort)ownerNodeSize.X, (ushort)(ownerNodeSize.Y - config.AdditionalHeight));
        }

        ApplyAdditionalEdits(addon, false);

        addon->Size -= new Vector2(0.0f, config.AdditionalHeight);
    }

    private unsafe void ResizeRenderNodeLists(AtkComponentTreeList* list, ushort targetHeight) {
        for (var index = 0; index < list->NumCategoryRenderers; ++index) {
            var category = list->CategoryItemRendererList[index];
            var renderer = category.AtkComponentListItemRenderer;
            if (renderer is null) continue;

            var rendererHeight = renderer->OwnerNode->AtkResNode.Height;
            if (rendererHeight is 0) continue;

            var requiredCapacity = targetHeight / rendererHeight + 2;
            if (category.NodeCount >= requiredCapacity) continue;

            rebuildRendererNodes?.Invoke((AtkComponentList*)list, (short)requiredCapacity, 0, 0);
        }
    }

    private static unsafe List<Pointer<AtkComponentTreeList>> GetShopList(AtkUnitBase* addon) {
        return addon->NameString switch {
            "ShopExchangeItem" => [ addon->GetComponentById<AtkComponentTreeList>(20) ],
            "Shop" => [ addon->GetComponentById<AtkComponentTreeList>(16) ],
            "GrandCompanySupplyList" => [
                addon->GetComponentById<AtkComponentTreeList>(23),
                addon->GetComponentById<AtkComponentTreeList>(24),
            ],
            "InclusionShop" => [ addon->GetComponentById<AtkComponentTreeList>(19) ],
            "SalvageItemSelector" => [ addon->GetComponentById<AtkComponentTreeList>(12) ],
            _ => throw new ArgumentOutOfRangeException($"{addon->NameString}'s GetShopList entry was not defined."),
        };
    }

    private unsafe void ApplyAdditionalEdits(AtkUnitBase* addon, bool isSetup) {
        if (config is null) return;

        var heightChange = isSetup ? config.AdditionalHeight : -config.AdditionalHeight;

        switch (addon->NameString) {
            case "GrandCompanySupplyList":
                addon->GetNodeById(25)->Position += new Vector2(0.0f, heightChange);
                break;

            case "Shop":
                addon->GetNodeById(18)->Position += new Vector2(0.0f, heightChange);
                break;
        }
    }
}
