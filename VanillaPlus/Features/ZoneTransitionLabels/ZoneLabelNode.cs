using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Overlays.UiOverlay;
using VanillaPlus.Utilities;

namespace VanillaPlus.Features.ZoneTransitionLabels;

public class ZoneLabelNode : OverlayNode {

    private readonly CancellationTokenSource cancellationSource;
    private readonly CancellationToken cancellationToken;
    private readonly BackgroundTextNode labelNode;
    private readonly ImGuiImageNode imageNode;
    private readonly ZoneWatcher watcher;
    private string? cityIconPath;
    private string? overworldIconPath;
    private string? housingIconPath;
    private string? currentIconPath;

    public ZoneLabelNode(ZoneWatcher zoneWatcher) {
        watcher = zoneWatcher;
        cancellationSource = new CancellationTokenSource();
        cancellationToken = cancellationSource.Token;

        labelNode = new BackgroundTextNode {
            TextColor = ColorHelper.GetColor(1),
            FontSize = 22,
            FontType = FontType.Axis,
            NodeFlags = NodeFlags.Visible,
        };
        labelNode.AttachNode(this);

        imageNode = new ImGuiImageNode {
            Position = new Vector2(-30.0f, 0.0f),
            Size = new Vector2(20.0f, 20.0f),
            FitTexture = true,
            IsVisible = false,
        };
        imageNode.AttachNode(this);

        _ = PreloadIconPathsAsync();
    }

    protected override void Dispose(bool isNativeDestructor) {
        if (IsDisposed) return;

        cancellationSource.Cancel();
        cancellationSource.Dispose();

        base.Dispose(isNativeDestructor);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        imageNode.Size = new Vector2(Height, Height);
        imageNode.Position = new Vector2(0.0f, 0.0f);

        labelNode.Size = new Vector2(Width - Height - 4.0f, Height);
        labelNode.Position = new Vector2(imageNode.Bounds.Right + 4.0f, 0.0f);

        Origin = Size / 2.0f;
    }

    protected override void OnUpdate() {
        IsVisible = TryUpdateLabel();
    }

    private Vector3 previousLocation = Vector3.Zero;

    private const float MinDistance = 10f;
    private const float MaxDistance = 350f;

    private readonly Vector2 minScale = new(0.5f, 0.5f);
    private readonly Vector2 maxScale = new(1.0f, 1.0f);

    private unsafe bool TryUpdateLabel() {
        if (IObjectTable.Get().LocalPlayer is not { } playerCharacter) return false;
        var player = (BattleChara*)playerCharacter.Address;

        if (player == null) return false;
        if (watcher.ZoneExits.Count is 0) return false;

        // Get the closest exit
        Vector3 playerPos = player->Position;
        var exit = watcher.GetClosestExit(playerPos, out var closestPoint);

        // If the player is flying, just get the closest point, else get the closest point on the ground.
        var state = player->MoveController.MovementState;
        closestPoint = state != MovementStateOptions.Normal ? closestPoint : exit.GetClosestGroundPoint(playerPos);
        closestPoint.Y += 1;

        // Check distance
        var distance = Vector3.DistanceSquared(playerPos, closestPoint);
        if (distance >= MaxDistance) return false;

        // Lerp to current location (maybe should be toggleable)
        var deltaTime = (float) IFramework.Get().UpdateDelta.TotalSeconds;

        if (IsVisible) {
            closestPoint = Vector3.Lerp(previousLocation, closestPoint, deltaTime * 30f);
        }

        previousLocation = closestPoint;

        // Update screen position
        if (!IGameGui.WorldToScreenAdjusted(closestPoint, out var screenPos)) return false;
        Position = screenPos - Origin;

        // Adjust scale (farther = smaller)
        var scale = ( distance - MinDistance ) / ( MaxDistance - MinDistance );
        Scale = Vector2.Lerp(maxScale, minScale, scale);

        // Update the text / icon
        var name = exit.Name;
        if (labelNode.String != name) {
            labelNode.String = name;

            Size = new Vector2(labelNode.TextNode.GetTextDrawSize(false).X + Height * 2.0f, Height);
            Origin = Size / 2.0f;
        }

        var targetIconPath = exit.TerritoryType.Value.TerritoryIntendedUse.RowId switch {
            0 => cityIconPath,      // City
            1 => overworldIconPath, // Overworld
            13 => housingIconPath,  // Housing ward
            _ => overworldIconPath, // Shouldn't occur, but just in case
        };

        if (targetIconPath is null) {
            currentIconPath = null;
            imageNode.IsVisible = false;
        }
        else if (!string.Equals(currentIconPath, targetIconPath, StringComparison.Ordinal)) {
            currentIconPath = targetIconPath;
            imageNode.TexturePath = targetIconPath;
            imageNode.IsVisible = true;
        }

        return true;
    }

    private async Task PreloadIconPathsAsync() {
        try {
            var cityPath = await RemoteImageAssetManager.GetRuntimeImagePathAsync(nameof(ZoneTransitionLabels), "CityIcon.png", cancellationToken);
            var overworldPath = await RemoteImageAssetManager.GetRuntimeImagePathAsync(nameof(ZoneTransitionLabels), "OverworldIcon.png", cancellationToken);
            var housingPath = await RemoteImageAssetManager.GetRuntimeImagePathAsync(nameof(ZoneTransitionLabels), "HousingIcon.png", cancellationToken);

            await IFramework.Get().Run(() => {
                if (IsDisposed || cancellationToken.IsCancellationRequested) return;
                cityIconPath = cityPath;
                overworldIconPath = overworldPath;
                housingIconPath = housingPath;
            }, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
        }
        catch (Exception exception) {
            IPluginLog.Get().Warning(exception, "Unable to prepare the zone transition icons.");
        }
    }
}
