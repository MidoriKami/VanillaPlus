using System;
using System.Numerics;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Simplified;

namespace VanillaPlus.Native.Nodes;

internal sealed class ModuleWarningNode : ResNode {

    private readonly IconImageNode warningIconNode;
    private readonly TextNode warningTitleNode;
    private readonly SimpleImageNode warningInfoNode;
    private readonly CircleButtonNode? retryCompatibilityButton;

    private bool isUpdatingSize;

    public ModuleWarningNode(string title, string warningMessage, uint iconId = 60073, bool showRetryButton = false) {
        warningIconNode = new IconImageNode {
            IconId = iconId,
        };
        warningIconNode.AttachNode(this);

        warningTitleNode = new TextNode {
            String = title,
            FontType = FontType.TrumpGothic,
            FontSize = 26,
            TextColor = new Vector4(1.0f, 0.72f, 0.24f, 1.0f),
            TextOutlineColor = new Vector4(0.12f, 0.07f, 0.02f, 1.0f),
            TextFlags = TextFlags.Edge,
        };
        warningTitleNode.AttachNode(this);

        warningInfoNode = new SimpleImageNode {
            TexturePath = "ui/uld/CircleButtons_hr1.tex",
            TextureCoordinates = new Vector2(112.0f, 84.0f),
            TextureSize = new Vector2(28.0f),
            TextTooltip = warningMessage,
        };
        warningInfoNode.AttachNode(this);

        if (showRetryButton) {
            retryCompatibilityButton = new CircleButtonNode {
                Icon = CircleButtonIcon.Refresh,
                TextTooltip = Strings.Tooltip_RetryCompatibility,
                OnClick = RetryCompatibilityCheck,
            };
            retryCompatibilityButton.AttachNode(this);
        }
        else {
            retryCompatibilityButton = null;
        }
    }

    private async void RetryCompatibilityCheck(CircleButtonNode circleButtonNode) {
        var button = retryCompatibilityButton;
        if (button is null) return;

        button.IsEnabled = false;
        button.HideTooltip();

        try {
            await System.ModificationManager.ReloadConflictedModules();
        }
        finally {
            await IFramework.Get().Run(() => {
                if (IsDisposed) return;

                button.IsEnabled = true;
            });
        }
    }

    public void SetLayoutWidth(float width) {
        Width = width;
        UpdateSize();
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        UpdateSize();
    }

    private void UpdateSize() {
        if (isUpdatingSize) return;

        isUpdatingSize = true;

        const float iconSize = 32.0f;
        const float infoSize = 28.0f;
        const float spacing = 8.0f;
        const float warningHeight = 48.0f;
        const uint titleFontSize = 26;

        var retrySize = retryCompatibilityButton is null ? 0.0f : infoSize;
        var spacingCount = retryCompatibilityButton is null ? 2.0f : 3.0f;
        var controlsWidth = infoSize + (retryCompatibilityButton is null ? 0.0f : retrySize + spacing);
        var maxTitleWidth = Math.Max(0.0f, Width - iconSize - controlsWidth - spacing * spacingCount);
        warningTitleNode.FontSize = titleFontSize;

        var titleTextWidth = warningTitleNode.GetTextDrawSize().X;
        if (titleTextWidth > maxTitleWidth && titleTextWidth > 0.0f) {
            warningTitleNode.FontSize = Math.Max(1u, (uint)Math.Floor(titleFontSize * maxTitleWidth / titleTextWidth));
        }

        var titleWidth = Math.Min(warningTitleNode.GetTextDrawSize().X, maxTitleWidth);
        var groupWidth = iconSize + controlsWidth + titleWidth + spacing * spacingCount;
        var groupLeft = Math.Max(0.0f, (Width - groupWidth) / 2.0f);
        var iconTop = (warningHeight - iconSize) / 2.0f;
        var titleLeft = groupLeft + iconSize + spacing;
        var infoLeft = titleLeft + titleWidth + spacing;

        warningIconNode.Size = new Vector2(iconSize);
        warningIconNode.Position = new Vector2(groupLeft, iconTop);

        warningTitleNode.AlignmentType = AlignmentType.Center;
        warningTitleNode.Position = new Vector2(titleLeft, (warningHeight - 32.0f) / 2.0f);
        warningTitleNode.Size = new Vector2(titleWidth, 32.0f);

        warningInfoNode.Size = new Vector2(infoSize);
        warningInfoNode.Position = new Vector2(infoLeft, (warningHeight - infoSize) / 2.0f);

        if (retryCompatibilityButton is not null) {
            retryCompatibilityButton.Size = new Vector2(retrySize);
            retryCompatibilityButton.Position = new Vector2(infoLeft + infoSize + spacing, (warningHeight - retrySize) / 2.0f);
        }

        if (Math.Abs(Height - warningHeight) > 0.5f) {
            Height = warningHeight;
        }

        isUpdatingSize = false;
    }
}
