using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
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

    private DynamicAddonController? addonController;
    private BiggerListWindowsConfig? config;

    public override async Task OnEnableAsync() {
        config = await BiggerListWindowsConfig.Load();

        unsafe {
            addonController = new DynamicAddonController {
                AddonNames = [..shopAddonNames],
                OnPreSetup = OnShopPreSetup,
                OnFinalize = OnShopFinalize,
            };
        }

        await addonController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await addonController.DisposeAsyncSafe();
        addonController = null;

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

            listNode.Value->ResizeHeight(config.AdditionalHeight);
        }

        ApplyAdditionalEdits(addon, config.AdditionalHeight);

        addon->Size += new Vector2(0.0f, config.AdditionalHeight);
    }

    private unsafe void OnShopFinalize(AtkUnitBase* addon) {
        if (config is null) return;

        foreach (var listNode in GetShopList(addon)) {
            if (listNode.Value is null) continue;

            listNode.Value->ResizeHeight(-config.AdditionalHeight);
        }

        ApplyAdditionalEdits(addon, -config.AdditionalHeight);

        addon->Size -= new Vector2(0.0f, config.AdditionalHeight);
    }

    private static unsafe List<Pointer<AtkComponentList>> GetShopList(AtkUnitBase* addon) {
        return addon->NameString switch {
            "ShopExchangeItem" => [ addon->GetComponentById<AtkComponentList>(20) ],
            "Shop" => [ addon->GetComponentById<AtkComponentList>(16) ],
            "GrandCompanySupplyList" => [
                addon->GetComponentById<AtkComponentList>(23),
                addon->GetComponentById<AtkComponentList>(24),
            ],
            "InclusionShop" => [ addon->GetComponentById<AtkComponentList>(19) ],
            "SalvageItemSelector" => [ addon->GetComponentById<AtkComponentList>(12) ],
            _ => throw new ArgumentOutOfRangeException($"{addon->NameString}'s GetShopList entry was not defined."),
        };
    }

    private unsafe void ApplyAdditionalEdits(AtkUnitBase* addon, float heightChange) {
        if (config is null) return;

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
