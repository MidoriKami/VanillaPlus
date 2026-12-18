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

        // Get item search results from InfoProxy ItemSearch
        var itemSearch = AgentItemSearch.Instance()->InfoProxyItemSearch;
        var itemListings = itemSearch->Listings;
        var listingCount = (int)itemSearch->ListingCount;

        if (itemSearch->SearchItemId is 0) return;
        if (listingCount <= 0) return;
        if (listingCount > itemListings.Length) return;
        if (!itemSearch->WaitingForListings) return;

        // Get the icon information from RetainerSell to know if we are selling HQ or NQ
        var addonRetainerSell = (AddonRetainerSell*)RaptureAtkUnitManager.Instance()->GetAddonByName("RetainerSell");

        if (addonRetainerSell is null) return;
        if (addonRetainerSell->ItemIcon is null) return;
        if (addonRetainerSell->ItemName is null) return;

        var sellIconId = addonRetainerSell->ItemIcon->IconId;
        var searchIconId = addon->ItemIcon is null ? 0 : addon->ItemIcon->IconId;

        var isSellingHqItem = sellIconId > 1_000_000;

        var sellBaseIconId = sellIconId > 1_000_000 ? sellIconId - 1_000_000 : sellIconId;
        var searchBaseIconId = searchIconId > 1_000_000 ? searchIconId - 1_000_000 : searchIconId;

        if (sellBaseIconId != searchBaseIconId) return;

        var hasEligibleListing = false;
        var cheapestPrice = 0u;
        foreach (var listing in itemListings[..listingCount]) {
            if (listing.ItemId != itemSearch->SearchItemId) continue;
            if (listing.IsHqItem != isSellingHqItem) continue;
            if (listing.UnitPrice is 0) continue;

            if (hasEligibleListing && listing.UnitPrice >= cheapestPrice) continue;

            cheapestPrice = listing.UnitPrice;
            hasEligibleListing = true;
        }

        if (!hasEligibleListing) return;

        itemPrices?[sellIconId] = cheapestPrice;
        IPluginLog.Get().Debug($"[MarketUndercut] Updating Price for IconID: {sellIconId} to {cheapestPrice}");
    }

    private unsafe void OnItemSearchResultsFinalized(AddonEvent type, AddonArgs args) {
        if (itemPrices is null) return;

        var addonRetainerSell = (AddonRetainerSell*)RaptureAtkUnitManager.Instance()->GetAddonByName("RetainerSell");
        if (addonRetainerSell is null) return;
        if (addonRetainerSell->ItemIcon is null) return;

        var iconId = addonRetainerSell->ItemIcon->IconId;

        if (itemPrices.TryGetValue(iconId, out var itemPrice)) {
            addonRetainerSell->AskingPrice->SetValue((int) itemPrice - 1);
        }
    }
}
