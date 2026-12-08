using System;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Controls.Modal;
using KamiToolKit.Controls.Search;
using KamiToolKit.UI.Nodes.Components;
using Lumina.Data.Parsing.Uld;

namespace VanillaPlus.Features.GearsetRedirect;

/// <summary>
/// Window used to create a new <see cref="RedirectionConfig"/>
/// </summary>
public class NewRedirectionAddon : AbstractModalAddon<RedirectionConfig> {

    [SetsRequiredMembers]
    public NewRedirectionAddon() {
        InternalName = "CreateGearsetRedirection";
        Title = Strings.GearsetRedirect_AddRedirectionTitle;
        Size = new Vector2(400.0f, 200.0f);
    }

    /// <summary>
    /// Creates and shows a modal for creating a new redirection.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the modal operation.</param>
    /// <returns>The created redirection, or <see langword="null"/> if the modal is canceled or closed.</returns>
    public static Task<RedirectionConfig?> ShowAsync(CancellationToken cancellationToken = default)
        => AbstractModalAddon<RedirectionConfig>.ShowAsync<NewRedirectionAddon>(cancellationToken);

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        base.OnSetup(addon, atkValueSpan);

        nestedModalCancellationSource = CancellationTokenSource.CreateLinkedTokenSource(ModalCancellationToken);
        newRedirectionConfig = new RedirectionConfig();

        NativeUiBuilder.Create(ContentSize, ContentStartPosition, builder => builder
            .VerticalList(listBuilder => listBuilder
                .Row(Strings.GearsetRedirect_LabelSwitchToGearset,
                    rowBuilder => rowBuilder.TextButton(Strings.GearsetRedirect_ButtonSelectGearset, OnGearsetButtonClicked, out gearsetButtonNode, node => node.Height = 26.0f),
                    configureSplit: node => node.Height = 26.0f)
                .Row(Strings.GearsetRedirect_LabelWhenInZone,
                    rowBuilder => rowBuilder.TextButton(Strings.GearsetRedirect_ButtonSelectZone, OnTerritoryButtonClicked, out territoryButtonNode, node => node.Height = 26.0f),
                    configureSplit: node => node.Height = 26.0f),
            configure: node => {
                node.FirstItemSpacing = 24.0f;
                node.ItemSpacing = 8.0f;
            })
            .RatioSplit([0.5f, 0.5f], configure: node => {
                node.ShowSeparators = false;
            },
            left => left.TextButton(string.Empty, OnConfirmClicked, configure: node => {
                node.TextId = 1; // "OK"
                node.SheetType = NodeData.SheetType.Addon;
            }),
            right => right.TextButton(string.Empty, OnCancelClicked, configure: node => {
                node.TextId = 2; // "Cancel"
                node.SheetType = NodeData.SheetType.Addon;
            })))
        .AttachNode(this);
    }

    protected override unsafe void OnFinalize(AtkUnitBase* addon) {
        nestedModalCancellationSource?.Cancel();
        nestedModalCancellationSource?.Dispose();
        nestedModalCancellationSource = null;

        gearsetButtonNode = null;
        territoryButtonNode = null;

        base.OnFinalize(addon);
    }

    private void OnConfirmClicked()
        => Complete(newRedirectionConfig is { TerritoryType: not 0 } ? newRedirectionConfig : null);

    private void OnCancelClicked()
        => Complete(null);

    private async void OnGearsetButtonClicked() {
        try {
            var cancellationToken = nestedModalCancellationSource?.Token ?? ModalCancellationToken;
            var results = await GearsetSearchAddon.ShowAsync(cancellationToken);
            if (results is not [ var result, .. ]) return;

            newRedirectionConfig.AlternateGearsetId = result.Id;
            gearsetButtonNode?.String = result.NameString;
        }
        catch (Exception exception) {
            IPluginLog.Get().Error(exception, "Failed to select an alternate gearset.");
        }
    }

    private async void OnTerritoryButtonClicked() {
        try {
            var cancellationToken = nestedModalCancellationSource?.Token ?? ModalCancellationToken;
            var results = await TerritoryTypeSearchAddon.ShowAsync(cancellationToken);
            if (results is not [ var result, .. ]) return;

            newRedirectionConfig.TerritoryType = result.RowId;
            territoryButtonNode?.String = result.PlaceName.ValueNullable?.Name.ToString() ?? string.Empty;
        }
        catch (Exception exception) {
            IPluginLog.Get().Error(exception, "Failed to select a territory.");
        }
    }

    private RedirectionConfig newRedirectionConfig = new();
    private TextButtonNode? gearsetButtonNode;
    private TextButtonNode? territoryButtonNode;
    private CancellationTokenSource? nestedModalCancellationSource;
}
