using System;
using System.Drawing;
using System.Numerics;
using Dalamud.Interface;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Overlays.UiOverlay;
using Lumina.Text.ReadOnly;

namespace VanillaPlus.Features.PositionalHelper;

public sealed class PositionalHelperInfoNode : OverlayNode {
    private readonly TextNode feedbackText;
    private DateTime visibleUntil;
    private string currentMessage = string.Empty;
    private Vector4 currentColor = Vector4.One;

    public required PositionalHelperConfig Config { get; init; }

    public PositionalHelperInfoNode() {
        feedbackText = new TextNode {
            Size = new Vector2(420.0f, 38.0f),
            AlignmentType = AlignmentType.Center,
            FontSize = 24,
            TextFlags = TextFlags.Edge | TextFlags.Glare,
            TextOutlineColor = KnownColor.Black.Vector(),
        };
        feedbackText.AttachNode(this);

        IsVisible = false;
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        feedbackText.Size = Size;
        Origin = Size / 2.0f;
    }

    protected override void OnUpdate() {
        EnableMoving = Config.IsMoveable;

        if (Config.IsStyleDirty) {
            Scale = new Vector2(Math.Clamp(Config.Scale, 0.5f, 3.0f));
            Size = new Vector2(420.0f, 38.0f);

            feedbackText.FontSize = (uint)Math.Clamp(Config.FontSize, 8, 48);
            feedbackText.FontType = Config.FontType;
            feedbackText.TextFlags = (Config.TextGlare ? TextFlags.Glare : TextFlags.None) | TextFlags.Edge;
            feedbackText.TextOutlineColor = Config.TextOutlineColor;

            Config.IsStyleDirty = false;
        }

        var showFeedback = DateTime.UtcNow < visibleUntil;
        if (Config.IsMoveable || Config.EnablePreview && !showFeedback) {
            feedbackText.String = Strings.PositionalHelper_MovePlaceholder;
            feedbackText.TextColor = new Vector4(0.65f, 0.85f, 1.0f, 1.0f);
            IsVisible = true;
            return;
        }

        feedbackText.String = currentMessage;
        feedbackText.TextColor = currentColor;

        IsVisible = showFeedback;
    }

    public void Show(ReadOnlySeString actionName, bool isSuccess) {
        var message = string.Format(isSuccess ? Strings.PositionalHelper_SuccessCue : Strings.PositionalHelper_MissCue, actionName);

        Show(message, isSuccess ? Config.HitColor : Config.MissColor);
    }

    private void Show(string message, Vector4 color) {
        currentMessage = message;
        currentColor = color;

        feedbackText.String = currentMessage;
        feedbackText.TextColor = currentColor;

        visibleUntil = DateTime.UtcNow.AddSeconds(2.0);
        IsVisible = true;
    }
}
