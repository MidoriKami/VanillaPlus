using System.Collections.Generic;
using System.Threading.Tasks;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.MarketUndercut;

public class MarketUndercut : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = "Market Undercut",
        Description = "After viewing an items price history, sets the sell price of that item -1 when selling.",
        Type = ModificationType.GameBehavior,
        Authors = ["MidoriKami"],
    };

    // IconId:Price mapping.
    private Dictionary<uint, uint>? itemPrices;

    public override Task OnEnableAsync() {
        itemPrices = [];

        IAddonLifecycle.Get().RegisterListener(AddonEvent.PostRequestedUpdate, "ItemSearchResult", OnItemSearchResultsUpdate);
        IAddonLifecycle.Get().RegisterListener(AddonEvent.PreFinalize, "ItemSearchResult", OnItemSearchResultsFinalized);

        return Task.CompletedTask;
    }

    public override Task OnDisableAsync() {
        IAddonLifecycle.Get().UnregisterListener(OnItemSearchResultsUpdate, OnItemSearchResultsFinalized);

        itemPrices = null;

        return Task.CompletedTask;
    }

    private unsafe void OnItemSearchResultsUpdate(AddonEvent type, AddonArgs args) {
        var addon = args.GetAddonPointer<AddonItemSearchResult>();
        var callbackInfo = addon->AtkUnitBase.GetCallbackHandlerInfo();
        if (callbackInfo?.AgentId is not AgentId.ItemSearch) return;

        var itemSearch = AgentItemSearch.Instance()->InfoProxyItemSearch;
        if (!itemSearch->WaitingForListings) return; // This variable is named backwards in CS, it's true when it's NOT waiting.

        var itemListings = itemSearch->Listings;
        var listingCount = (int)itemSearch->ListingCount;
        if (listingCount <= 0 || listingCount > itemListings.Length) return;

        // Grab the exact icon id being used by RetainerSell, it will indicate if we are looking for HQ or NQ.
        var addonRetainerSell = (AddonRetainerSell*)RaptureAtkUnitManager.Instance()->GetAddonByName("RetainerSell");
        if (addonRetainerSell is null) return;

        var icon = addonRetainerSell->ItemIcon->IconId;

        var cheapestListing = itemListings[0];
        var hasEligibleListing = false;
        foreach (var listing in itemListings[..listingCount]) {
            if (icon > 1_000_000 && !listing.IsHqItem) continue;
            if (hasEligibleListing && listing.UnitPrice >= cheapestListing.UnitPrice) continue;

            cheapestListing = listing;
            hasEligibleListing = true;
        }

        if (!hasEligibleListing) return;

        itemPrices?[icon] = cheapestListing.UnitPrice;
        IPluginLog.Get().Debug($"[MarketUndercut] Updated price for IconId: {icon} to {cheapestListing.UnitPrice}");
    }

    private unsafe void OnItemSearchResultsFinalized(AddonEvent type, AddonArgs args) {
        if (itemPrices is null) return;

        var addonRetainerSell = (AddonRetainerSell*)RaptureAtkUnitManager.Instance()->GetAddonByName("RetainerSell");
        if (addonRetainerSell is null) return;

        var iconId = addonRetainerSell->ItemIcon->IconId;

        if (itemPrices.TryGetValue(iconId, out var itemPrice)) {
            addonRetainerSell->AskingPrice->SetValue((int) itemPrice - 1);
        }
    }
}
