using System;
using System.Drawing;
using System.Numerics;
using Dalamud.Interface;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Overlays.UiOverlay;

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
    }

    protected override void OnUpdate() {
        EnableMoving = Config.IsMoveable;

        if (Config.IsMoveable) {
            feedbackText.String = Strings.PositionalHelper_MovePlaceholder;
            feedbackText.TextColor = new Vector4(0.65f, 0.85f, 1.0f, 1.0f);
            IsVisible = true;
            return;
        }

        feedbackText.String = currentMessage;
        feedbackText.TextColor = currentColor;

        IsVisible = DateTime.UtcNow < visibleUntil;
    }

    public void Show(string actionName, bool isSuccess) {
        var message = string.Format(isSuccess ? Strings.PositionalHelper_SuccessCue : Strings.PositionalHelper_MissCue, actionName);

        var color = isSuccess
            ? new Vector4(0.35f, 1.0f, 0.35f, 1.0f)
            : new Vector4(1.0f, 0.35f, 0.35f, 1.0f);

        Show(message, color);
    }

    public void ShowLearned(string actionName, bool isComboed) {
        var message = string.Format(isComboed ? Strings.PositionalHelper_LearnedComboedCue : Strings.PositionalHelper_LearnedUncomboedCue, actionName);

        Show(message, new Vector4(0.65f, 0.85f, 1.0f, 1.0f));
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
