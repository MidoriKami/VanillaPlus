using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI.Nodes.Components;
using Lumina.Excel.Sheets;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.LocationDisplay;

public class LocationDisplay : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_LocationDisplay,
        Description = Strings.ModificationDescription_LocationDisplay,
        ImageName = "LocationDisplay.png",
        Authors = ["MidoriKami"],
        Type = ModificationType.UserInterface,
        CompatibilityModule = new PluginCompatibilityModule("WhereAmIAgain"),
    };

    private IDtrBarEntry? dtrBarEntry;
    private PlaceName? currentContinent;
    private PlaceName? currentRegion;
    private PlaceName? currentSubArea;
    private PlaceName? currentTerritory;
    private string? currentWard;
    private byte lastHousingDivision;
    private sbyte lastHousingPlot;
    private short lastHousingRoom;
    private sbyte lastHousingWard;
    private uint lastInstanceId;
    private uint lastRegion;
    private uint lastSubArea;
    private uint lastTerritory;
    private bool locationChanged;

    private static unsafe TerritoryInfo* AreaInfo => TerritoryInfo.Instance();
    private static unsafe HousingManager* HousingInfo => HousingManager.Instance();

    private LocationDisplayConfig? config;

    private TextInputNode? entryInputNode;
    private TextInputNode? tooltipInputNode;

    public override async Task OnEnableAsync() {
        config = await LocationDisplayConfig.Load();
        config.OnSave += UpdateDtrText;

        dtrBarEntry = IDtrBar.Get().Get(Strings.LocationDisplay_DtrEntryName);

        locationChanged = true;

        IFramework.Get().Update += OnFrameworkUpdate;
        IClientState.Get().TerritoryChanged += OnZoneChange;
    }

    public override Task OnDisableAsync() {
        IFramework.Get().Update -= OnFrameworkUpdate;
        IClientState.Get().TerritoryChanged -= OnZoneChange;

        dtrBarEntry?.Remove();
        dtrBarEntry = null;

        config?.OnSave -= UpdateDtrText;

        config = null;

        return Task.CompletedTask;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(4.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.LocationDisplay_ConfigTitle, 16)
            .Spacer(1.0f)
            .Separator()
            .Spacer(4.0f)
            .TextWrapped(Strings.Label_LocationDisplayInstructions, 8)
            .Spacer(6.0f)
            .TextCentered(Strings.LocationDisplay_InfoBarEntryLabel, 16)
            .Spacer(1.0f)
            .Separator()
            .Spacer(4.0f)
            .RatioSplit([0.72f, 0.28f], configure: configureSplit => {
                configureSplit.ShowSeparators = false;
            },
            inputBuilder => inputBuilder.InputText(
                newValue => OnFormatStringChanged(newValue.ToString(), isTooltip: false),
                out entryInputNode,
                config?.FormatString),
            buttonBuilder => buttonBuilder.TextButton(
                Strings.LocationDisplay_ResetButton,
                () => ResetFormatString(isTooltip: false)))
            .Spacer(6.0f)
            .TextCentered(Strings.LocationDisplay_InfoBarTooltipLabel, 16)
            .Spacer(1.0f)
            .Separator()
            .Spacer(4.0f)
            .RatioSplit([0.72f, 0.28f], configure: configureSplit => {
                configureSplit.ShowSeparators = false;
            },
            inputBuilder => inputBuilder.InputText(
                newValue => OnFormatStringChanged(newValue.ToString(), isTooltip: true),
                out tooltipInputNode,
                config?.TooltipFormatString),
            buttonBuilder => buttonBuilder.TextButton(
                Strings.LocationDisplay_ResetButton,
                () => ResetFormatString(isTooltip: true)))
            .Spacer(6.0f)
            .TextCentered(Strings.Common_Settings, 16)
            .Spacer(1.0f)
            .Separator()
            .Spacer(4.0f)
            .CheckboxRow(Strings.LocationDisplay_ShowInstanceNumber, config?.ShowInstanceNumber ?? false, newValue => {
                config?.ShowInstanceNumber = newValue;
                config?.Save();
            })
            .Spacer(2.0f)
            .CheckboxRow(Strings.LocationDisplay_ShowPreciseHousing, config?.UsePreciseHousingLocation ?? false, newValue => {
                config?.UsePreciseHousingLocation = newValue;
                config?.Save();
            }),
        listNode => listNode.ItemSpacing = 2.0f);

    public override void UnloadConfigUi() {
        entryInputNode = null;
        tooltipInputNode = null;
    }

    private void OnFormatStringChanged(string formatString, bool isTooltip) {
        var currentConfig = config;
        if (currentConfig is null) return;

        var inputNode = isTooltip ? tooltipInputNode : entryInputNode;
        if (BracesMismatched(formatString)) {
            inputNode?.IsError = true;
            return;
        }

        if (isTooltip) {
            currentConfig.TooltipFormatString = formatString;
        }
        else {
            currentConfig.FormatString = formatString;
        }

        currentConfig.Save();
        inputNode?.IsError = false;
    }

    private void ResetFormatString(bool isTooltip) {
        var currentConfig = config;
        if (currentConfig is null) return;

        var inputNode = isTooltip ? tooltipInputNode : entryInputNode;
        var defaultFormatString = isTooltip ? Strings.LocationDisplay_DefaultTooltipFormat : Strings.LocationDisplay_DefaultEntryFormat;

        inputNode?.IsError = false;
        inputNode?.SetValueSilent(defaultFormatString);

        if (isTooltip) {
            currentConfig.TooltipFormatString = defaultFormatString;
        }
        else {
            currentConfig.FormatString = defaultFormatString;
        }

        currentConfig.Save();
    }

    private void OnZoneChange(uint u)
        => locationChanged = true;

    private void OnFrameworkUpdate(IFramework framework) {
        if (config is null) return;
        if (IObjectTable.Get().LocalPlayer is null) return;

        UpdateRegion();
        UpdateSubArea();
        UpdateTerritory();
        UpdateInstanceId();

        if (config.UsePreciseHousingLocation) {
            UpdatePreciseHousing();
        }
        else {
            UpdateHousing();
        }

        if (locationChanged) {
            UpdateDtrText();
        }
    }

    private void UpdateDtrText() {
        if (config is null || dtrBarEntry is null) return;

        var dtrString = FormatString(config.FormatString);
        var tooltipString = FormatString(config.TooltipFormatString);

        dtrBarEntry.Text = dtrString;
        dtrBarEntry.Tooltip = tooltipString.Replace(@"\n", "\n");
        locationChanged = false;
    }

    private string GetStringForIndex(int index) => index switch {
        0 => currentContinent?.Name.ToString() ?? string.Empty,
        1 => currentTerritory?.Name.ToString() ?? string.Empty,
        2 => currentRegion?.Name.ToString() ?? string.Empty,
        3 => currentSubArea?.Name.ToString() ?? string.Empty,
        4 => currentWard ?? string.Empty,
        _ => string.Empty,
    };

    private unsafe string FormatString(string inputFormat) {
        if (config is null) return string.Empty;

        try {
            var preTextEnd = inputFormat.IndexOf('{');
            var postTextStart = inputFormat.LastIndexOf('}') + 1;
            var workingSegment = inputFormat[preTextEnd..postTextStart];

            // Get all the segments and the text before them
            // If the segment itself resolves to an empty modifier, we omit the preceding text.
            var splits = workingSegment.Split('}');
            var internalString = string.Empty;
            foreach (var segment in splits) {
                if (segment.IsNullOrEmpty()) continue;

                var separator = segment[..^2];
                var location = GetStringForIndex(int.Parse(segment[^1..]));

                if (location.IsNullOrEmpty()) continue;
                internalString += internalString == string.Empty ? $"{location}" : $"{separator}{location}";
            }

            if (config.ShowInstanceNumber) {
                internalString += GetCharacterForInstanceNumber(UIState.Instance()->PublicInstance.InstanceId);
            }

            return inputFormat[..preTextEnd] + internalString + inputFormat[postTextStart..];
        }
        catch (Exception) {
            // If the format is empty, it'll throw an exception, but some people might still want instance numbers.
            if (config.ShowInstanceNumber) {
                return GetCharacterForInstanceNumber(UIState.Instance()->PublicInstance.InstanceId);
            }

            // Ignore all other exceptions and return empty.
        }

        return string.Empty;
    }

    private static string GetCharacterForInstanceNumber(uint instance) {
        if (instance == 0) return string.Empty;

        return $" {((SeIconChar)((int)SeIconChar.Instance1 + (instance - 1))).ToIconChar()}";
    }

    private void UpdateTerritory() {
        if (lastTerritory != IClientState.Get().TerritoryType) {
            lastTerritory = IClientState.Get().TerritoryType;
            var territory = GetCurrentTerritory();

            currentTerritory = territory.PlaceName.Value;
            currentContinent = territory.PlaceNameRegion.Value;
            locationChanged = true;
        }
    }

    private unsafe void UpdateInstanceId() {
        if (lastInstanceId != UIState.Instance()->PublicInstance.InstanceId) {
            lastInstanceId = UIState.Instance()->PublicInstance.InstanceId;

            locationChanged = true;
        }
    }

    private unsafe void UpdateSubArea() {
        if (lastSubArea != AreaInfo->SubAreaPlaceNameId) {
            lastSubArea = AreaInfo->SubAreaPlaceNameId;
            currentSubArea = GetPlaceName(AreaInfo->SubAreaPlaceNameId);
            locationChanged = true;
        }
    }

    private unsafe void UpdateRegion() {
        if (lastRegion != AreaInfo->AreaPlaceNameId) {
            lastRegion = AreaInfo->AreaPlaceNameId;
            currentRegion = GetPlaceName(AreaInfo->AreaPlaceNameId);
            locationChanged = true;
        }
    }

    private unsafe void UpdateHousing() {
        if (HousingInfo is null || HousingInfo->CurrentTerritory is null) {
            currentWard = null;
            return;
        }

        var ward = (sbyte)(HousingInfo->GetCurrentWard() + 1);

        if (lastHousingWard != ward) {
            lastHousingWard = ward;
            currentWard = Strings.LocationDisplay_WardFormat.Format(ward);
            locationChanged = true;
        }
    }

    private unsafe void UpdatePreciseHousing() {
        if (HousingInfo is null) {
            currentWard = null;
            return;
        }

        var ward = HousingInfo->GetCurrentWard();
        var room = HousingInfo->GetCurrentRoom();
        var plot = HousingInfo->GetCurrentPlot();
        var division = HousingInfo->GetCurrentDivision();

        if (ward != lastHousingWard || room != lastHousingRoom || plot != lastHousingPlot || division != lastHousingDivision) {
            lastHousingWard = ward;
            lastHousingRoom = room;
            lastHousingPlot = plot;
            lastHousingDivision = division;
            currentWard = GetCurrentHouseAddress();
            locationChanged = true;
        }
    }

    private unsafe string GetCurrentHouseAddress() {
        var housingManager = HousingManager.Instance();
        if (housingManager == null) return string.Empty;
        var strings = new List<string>();

        var ward = housingManager->GetCurrentWard() + 1;
        if (ward is 0) return string.Empty;

        var plot = housingManager->GetCurrentPlot();
        var room = housingManager->GetCurrentRoom();
        var division = housingManager->GetCurrentDivision();

        strings.Add(Strings.LocationDisplay_WardFormat.Format(ward));
        if (division is 2 || plot is >= 30 or -127) strings.Add(Strings.LocationDisplay_SubdivisionLabel);

        switch (plot) {
            case < -1:
                var apartmentValue = room is 0
                                         ? Strings.LocationDisplay_ApartmentFormat.Format(Strings.LocationDisplay_ApartmentLobby)
                                         : Strings.LocationDisplay_ApartmentFormat.Format(room);
                strings.Add(apartmentValue);
                break;

            case > -1:
                strings.Add(Strings.LocationDisplay_PlotFormat.Format(plot + 1));
                if (room > 0) {
                    strings.Add(Strings.LocationDisplay_RoomFormat.Format(room));
                }
                break;
        }

        return string.Join(" ", strings);
    }

    private static PlaceName GetPlaceName(uint row)
        => IDataManager.Get().GetExcelSheet<PlaceName>().GetRow(row);

    private static bool BracesMismatched(string formatString)
        => formatString.Count(character => character is '{') != formatString.Count(character => character is '}');

    private static unsafe TerritoryType GetCurrentTerritory() {
        if (HousingInfo is not null && HousingInfo->IsInside()) {
            return IDataManager.Get().GetExcelSheet<TerritoryType>().GetRow(HousingManager.GetOriginalHouseTerritoryTypeId());
        }
        else {
            return IDataManager.Get().GetExcelSheet<TerritoryType>().GetRow(IClientState.Get().TerritoryType);
        }
    }
}
