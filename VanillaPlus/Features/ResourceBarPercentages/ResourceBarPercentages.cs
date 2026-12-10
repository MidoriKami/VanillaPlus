using System.Globalization;
using System.Threading.Tasks;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using Lumina.Excel.Sheets;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.ResourceBarPercentages;

public class ResourceBarPercentages : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_ResourceBarPercentages,
        Description = Strings.ModificationDescription_ResourceBarPercentages,
        ImageName = "ResourcePercentages.png",
        Type = ModificationType.UserInterface,
        Authors = ["Zeffuro"],
        Tags = ["Party List", "Parameter Bars"],
    };

    private ResourceBarPercentagesConfig? config;

    private const short MpDisabledXOffset = -17;
    private const short MpEnabledXOffset = 4;
    private static readonly float[] ConfigRowRatios = [0.66f, 0.34f];

    public override async Task OnEnableAsync() {
        config = await ResourceBarPercentagesConfig.Load();
        config.OnSave += OnConfigChanged;

        IAddonLifecycle.Get().RegisterListener(AddonEvent.PostDraw, "_ParameterWidget", OnParameterDraw);
        IAddonLifecycle.Get().RegisterListener(AddonEvent.PostRequestedUpdate, "_ParameterWidget", OnParameterDraw);

        IAddonLifecycle.Get().RegisterListener(AddonEvent.PostDraw, "_PartyList", OnPartyListDraw);
        IAddonLifecycle.Get().RegisterListener(AddonEvent.PostRequestedUpdate, "_PartyList", OnPartyListDraw);
    }

    public override async Task OnDisableAsync() {
        IAddonLifecycle.Get().UnregisterListener(OnParameterDraw, OnPartyListDraw);

        await IFramework.Get().Run(() => {
            OnParameterDisable();
            OnPartyListDisable();
        });

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .RatioSplit([0.45f, 0.55f], configure => configure.LayoutFill = LayoutFill.Both,
            leftSplit => leftSplit.VerticalList(BuildLeftSection),
            rightSplit => rightSplit.VerticalList(BuildRightSection));

    private void BuildLeftSection(NodeBuilder listBuilder) => listBuilder
        .TextCentered(Strings.ResourceBarPercentages_CategoryPartyList, 18)
        .Spacer(2.0f)
        .Separator()
        .Spacer(6.0f)
        .CheckboxRow(Strings.ResourceBarPercentages_ShowOnPartyList, config?.PartyListEnabled ?? true, newValue => {
            config?.PartyListEnabled = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .CheckboxRow(Strings.ResourceBarPercentages_ApplyToPlayer, config?.PartyListSelf ?? true, newValue => {
            config?.PartyListSelf = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .CheckboxRow(Strings.ResourceBarPercentages_ApplyToPartyMembers, config?.PartyListMembers ?? true, newValue => {
            config?.PartyListMembers = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .CheckboxRow(Strings.ResourceBarPercentages_ChangeHp, config?.PartyListHpEnabled ?? true, newValue => {
            config?.PartyListHpEnabled = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .CheckboxRow(Strings.ResourceBarPercentages_ChangeMp, config?.PartyListMpEnabled ?? true, newValue => {
            config?.PartyListMpEnabled = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .CheckboxRow(Strings.ResourceBarPercentages_ChangeGp, config?.PartyListGpEnabled ?? true, newValue => {
            config?.PartyListGpEnabled = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .CheckboxRow(Strings.ResourceBarPercentages_ChangeCp, config?.PartyListCpEnabled ?? true, newValue => {
            config?.PartyListCpEnabled = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .Spacer(10.0f)
        .TextCentered(Strings.ResourceBarPercentages_CategoryExtra, 18)
        .Spacer(2.0f)
        .Separator()
        .Spacer(6.0f)
        .CheckboxRow(Strings.ResourceBarPercentages_DeadOrAliveMode, config?.DeadOrAliveModeEnabled ?? false, newValue => {
            config?.DeadOrAliveModeEnabled = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios);

    private void BuildRightSection(NodeBuilder listBuilder) => listBuilder
        .TextCentered(Strings.ResourceBarPercentages_CategoryParameterWidget, 18)
        .Spacer(2.0f)
        .Separator()
        .Spacer(6.0f)
        .CheckboxRow(Strings.ResourceBarPercentages_ShowOnParameterWidget, config?.ParameterWidgetEnabled ?? true, newValue => {
            config?.ParameterWidgetEnabled = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .CheckboxRow(Strings.ResourceBarPercentages_ChangeHp, config?.ParameterHpEnabled ?? true, newValue => {
            config?.ParameterHpEnabled = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .CheckboxRow(Strings.ResourceBarPercentages_ChangeMp, config?.ParameterMpEnabled ?? true, newValue => {
            config?.ParameterMpEnabled = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .CheckboxRow(Strings.ResourceBarPercentages_ChangeGp, config?.ParameterGpEnabled ?? true, newValue => {
            config?.ParameterGpEnabled = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .CheckboxRow(Strings.ResourceBarPercentages_ChangeCp, config?.ParameterCpEnabled ?? true, newValue => {
            config?.ParameterCpEnabled = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .Spacer(10.0f)
        .TextCentered(Strings.ResourceBarPercentages_CategoryPercentageSign, 18)
        .Spacer(2.0f)
        .Separator()
        .Spacer(6.0f)
        .CheckboxRow(Strings.ResourceBarPercentages_ShowPercentageSign, config?.PercentageSignEnabled ?? true, newValue => {
            config?.PercentageSignEnabled = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .Spacer(10.0f)
        .TextCentered(Strings.ResourceBarPercentages_CategoryPercentageFormat, 18)
        .Spacer(2.0f)
        .Separator()
        .Spacer(6.0f)
        .IntSliderRow(Strings.ResourceBarPercentages_DecimalPlaces, config?.DecimalPlaces ?? 0, 0, 2, newValue => {
            config?.DecimalPlaces = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios)
        .CheckboxRow(Strings.ResourceBarPercentages_ShowDecimalsBelowHundred, config?.ShowDecimalsBelowHundredOnly ?? false, newValue => {
            config?.ShowDecimalsBelowHundredOnly = newValue;
            config?.Save();
        }, ratios: ConfigRowRatios);

    private void OnConfigChanged() {
        if (config is null) return;

        if (!config.ParameterWidgetEnabled) {
            OnParameterDisable();
        }

        if (!config.PartyListEnabled) {
            OnPartyListDisable();
        }
    }

    private unsafe void OnParameterDraw(AddonEvent type, AddonArgs args) {
        if (config is null) return;
        if (!config.ParameterWidgetEnabled) return;

        var addon = args.GetAddon<AddonParameterWidget>();
        if (IObjectTable.Get().LocalPlayer is not { } localPlayer) return;

        addon->HealthAmount->SetText(GetCorrectHpText(localPlayer.CurrentHp, localPlayer.MaxHp, config.ParameterHpEnabled));

        var activeResource = GetActiveResource(localPlayer);
        addon->ManaAmount->SetText(GetCorrectText(activeResource.Current, activeResource.Max, activeResource.Enabled));
    }

    private unsafe void OnPartyListDraw(AddonEvent type, AddonArgs args) {
        if (config is null) return;
        if (!config.PartyListEnabled) return;

        var addon = args.GetAddon<AddonPartyList>();
        foreach (var member in addon->HudMembers) {
            var resetSelf = member.IsSelf() && !config.PartyListSelf;
            var resetOthers = !member.IsSelf() && !config.PartyListMembers;

            ApplyModification(member, resetSelf || resetOthers);
        }
    }

    private unsafe void OnPartyListDisable() {
        var addon = IGameGui.Get().GetAddonByName<AddonPartyList>("_PartyList");
        if (addon is null) return;

        foreach (var member in addon->HudMembers) {
            ApplyModification(member, true);
        }
    }

    private void ApplyModification(PartyListHudData hudData, bool revertToDefault = false) {
        if (config is null) return;

        ModifyPartyListHp(hudData, revertToDefault);
        ModifyPartyListParameter(hudData, revertToDefault);
    }

    private unsafe void ModifyPartyListHp(PartyListHudData hudData, bool revertToDefault) {
        if (config is null) return;

        var health = hudData.HudMember->HealthValues;
        if (health is null) return;

        var hpGaugeTextNode = hudData.PartyListMember->HPGaugeComponent->GetTextNodeById(2);
        if (hpGaugeTextNode is null) return;

        if (hudData.IsSelf() && config.PartyListSelf || !hudData.IsSelf() && !revertToDefault) {
            if (config.DeadOrAliveModeEnabled) {
                hpGaugeTextNode->SetText(health.Current > 0 ? Strings.ResourceBarPercentages_StatusAlive : Strings.ResourceBarPercentages_StatusDead);
            }
            else {
                hpGaugeTextNode->SetText(GetCorrectHpText((uint)health.Current, (uint)health.Max, config.PartyListHpEnabled));
            }
        }
        else {
            hpGaugeTextNode->SetText(health.Current.ToString());
        }
    }

    private unsafe void ModifyPartyListParameter(PartyListHudData hudData, bool revertToDefault) {
        if (config is null) return;

        if (hudData.HudMember->ClassJob is not { } classJob) return;

        var resourceGaugeNode = hudData.PartyListMember->MPGaugeBar;
        if (resourceGaugeNode is null) return;

        if (!hudData.IsSelf() && !classJob.IsNotCrafterGatherer) return;

        var shouldRevertResource = hudData.IsSelf() && !config.PartyListSelf || revertToDefault;
        var isMpDisabled = (!config.PartyListMpEnabled || shouldRevertResource) && classJob.IsNotCrafterGatherer;

        var resourceGaugeTextNode = resourceGaugeNode->GetTextNodeById(2);
        var resourceGaugeTextSubNode = resourceGaugeNode->GetTextNodeById(3);

        resourceGaugeTextNode->SetXShort(isMpDisabled ? MpDisabledXOffset : MpEnabledXOffset);

        var isPercentageEnabled = IsResourcePercentageEnabled(config, classJob);
        var newResourceText = GetCorrectPartyResourceText(hudData, isPercentageEnabled, shouldRevertResource);

        resourceGaugeTextNode->SetText(newResourceText);
        resourceGaugeTextSubNode->ToggleVisibility(isMpDisabled);
    }

    private unsafe void OnParameterDisable() {
        var addon = IGameGui.Get().GetAddonByName<AddonParameterWidget>("_ParameterWidget");
        if (addon is null) return;
        if (IObjectTable.Get().LocalPlayer is not { } localPlayer) return;

        var activeResource = GetActiveResource(localPlayer);

        addon->HealthAmount->SetText(localPlayer.CurrentHp.ToString());
        addon->ManaAmount->SetText(GetCorrectText(activeResource.Current, activeResource.Max, false));
    }

    // Check max HP for fights like Construct 7 on Ridorina Lighthouse to force showing their max HP
    private string GetCorrectHpText(uint current, uint max, bool enabled) {
        var maxHpModified = max is > 0 and < 50;
        return GetCorrectText(current, max, enabled && !maxHpModified);
    }

    private string GetCorrectText(uint current, uint max, bool enabled = true)
        => !enabled ? current.ToString() : FormatPercentage(current, max);

    private unsafe string GetCorrectPartyResourceText(PartyListHudData hudData, bool enabled = true, bool revertToDefault = false) {
        if (hudData.HudMember->ClassJob is not { } classJob) return string.Empty;

        var currentMana = (uint)hudData.NumberArrayData->CurrentMana;
        var maxMana = (uint)hudData.NumberArrayData->MaxMana;

        if (revertToDefault || classJob.IsNotCrafterGatherer && !enabled) {
            if (classJob.IsNotCrafterGatherer) {
                currentMana /= 100;
            }

            return currentMana.ToString();
        }

        return GetCorrectText(currentMana, maxMana, enabled);
    }

    private string FormatPercentage(uint current, uint max) {
        if (config is null) return current.ToString();

        if (max == 0) return "0" + (config.PercentageSignEnabled ? "%" : "");

        var percentage = current / (float)max * 100f;

        var percentSign = config.PercentageSignEnabled ? "%" : "";

        var format = config.ShowDecimalsBelowHundredOnly && percentage >= 100f ? "F0" : $"F{config.DecimalPlaces}";

        return percentage.ToString(format, CultureInfo.InvariantCulture) + percentSign;
    }

    private static bool IsResourcePercentageEnabled(ResourceBarPercentagesConfig resourceConfig, ClassJob classJob) {
        if (classJob.IsCrafter)
            return resourceConfig.PartyListCpEnabled;

        if (classJob.IsGatherer)
            return resourceConfig.PartyListGpEnabled;

        return resourceConfig.PartyListMpEnabled;
    }

    private ActiveResource GetActiveResource(IPlayerCharacter player) {
        var defaultResource = new ActiveResource(0, 0, false);
        if (config is null) return defaultResource;

        if (player.MaxMp > 0)
            return new ActiveResource(player.CurrentMp, player.MaxMp, config.ParameterMpEnabled);

        if (player.MaxGp > 0)
            return new ActiveResource(player.CurrentGp, player.MaxGp, config.ParameterGpEnabled);

        if (player.MaxCp > 0)
            return new ActiveResource(player.CurrentCp, player.MaxCp, config.ParameterCpEnabled);

        return defaultResource;
    }

    private record ActiveResource(uint Current, uint Max, bool Enabled);
}
