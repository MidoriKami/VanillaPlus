using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Primitives;
using VanillaPlus.Classes;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Native.Addons;

/// <summary>
/// Window that provides options to change an addons window size, and open keybind.
/// </summary>
public class AddonConfigAddon : NativeAddon {

    /// <summary>
    /// Sets the addon config entry this addon will edit.
    /// </summary>
    public required AddonConfig AddonConfig { get; init; }

    /// <summary>
    /// Gets or sets the action that is invoked when a setting is changed.
    /// </summary>
    public Action<AddonConfig>? OnConfigChanged { get; set; }

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        base.OnSetup(addon, atkValueSpan);

        SetWindowSize(390.0f, 360.0f);
        keybindModalCancellationSource = new CancellationTokenSource();

        var keybindLabelNode = new UnderlinedTextNode {
            Position = ContentStartPosition + new Vector2(0.0f, 10.0f),
            Size = new Vector2(ContentSize.X, 24.0f),
            String = Strings.AddonConfig_KeybindLabel,
        };
        keybindLabelNode.AttachNode(this);

        keybindTextNode = new TextNode {
            Position = new Vector2(ContentStartPosition.X, keybindLabelNode.Bounds.Bottom + 5.0f),
            Size = new Vector2(ContentSize.X, 35.0f),
            AlignmentType = AlignmentType.Center,
            FontSize = 14,
            LineSpacing = 14,
            TextColor = ColorHelper.GetColor(8),
            TextOutlineColor = ColorHelper.GetColor(7),
            TextFlags = TextFlags.Edge | TextFlags.AutoAdjustNodeSize,
            String = AddonConfig.Keybind.ToString(),
            MultiplyColor = AddonConfig.KeybindEnabled ? new Vector3(1.0f, 1.0f, 1.0f) : new Vector3(0.5f, 0.5f, 0.5f),
        };
        keybindTextNode.AttachNode(this);

        keybindEnableButtonNode = new TextButtonNode {
            Position = new Vector2(ContentStartPosition.X, keybindTextNode.Bounds.Bottom + 10.0f),
            Size = new Vector2(150.0f, 24.0f),
            String = AddonConfig.KeybindEnabled ? Strings.Common_Disable : Strings.Common_Enable,
            OnClick = OnKeybindToggleClicked,
        };
        keybindEnableButtonNode.AttachNode(this);

        var editKeybindButtonNode = new TextButtonNode {
            Size = new Vector2(150.0f, 24.0f),
            Position = new Vector2(ContentStartPosition.X + ContentSize.X - 150.0f, keybindTextNode.Bounds.Bottom + 10.0f),
            String = Strings.AddonConfig_ChangeKeybind,
            OnClick = OnEditKeybindClicked,
        };
        editKeybindButtonNode.AttachNode(this);

        var inputComboLabelNode = new UnderlinedTextNode {
            Position = new Vector2(ContentStartPosition.X - 2.0f, editKeybindButtonNode.Bounds.Bottom + 15.0f),
            Size = new Vector2(ContentSize.X, 24.0f),
            String = Strings.AddonConfig_WindowSizeLabel,
        };
        inputComboLabelNode.AttachNode(this);

        var windowSizeGridNode = new GridNode {
            Position = new Vector2(ContentStartPosition.X, inputComboLabelNode.Bounds.Bottom + 5.0f),
            Size = new Vector2(ContentSize.X, 50.0f),
            GridSize = new GridSize(2, 2),
        };
        windowSizeGridNode.AttachNode(this);

        var windowWidthTextNode = new TextNode {
            Size = windowSizeGridNode[0, 0].Size,
            AlignmentType = AlignmentType.Bottom,
            FontType = FontType.Axis,
            FontSize = 14,
            LineSpacing = 14,
            TextColor = ColorHelper.GetColor(8),
            TextOutlineColor = ColorHelper.GetColor(7),
            TextFlags = TextFlags.Edge | TextFlags.AutoAdjustNodeSize,
            String = Strings.AddonConfig_WindowWidthLabel,
        };
        windowWidthTextNode.AttachNode(windowSizeGridNode[0, 0]);

        var windowHeightTextNode = new TextNode {
            Size = windowSizeGridNode[1, 0].Size,
            AlignmentType = AlignmentType.Bottom,
            FontType = FontType.Axis,
            FontSize = 14,
            LineSpacing = 14,
            TextColor = ColorHelper.GetColor(8),
            TextOutlineColor = ColorHelper.GetColor(7),
            TextFlags = TextFlags.Edge | TextFlags.AutoAdjustNodeSize,
            String = Strings.AddonConfig_WindowHeightLabel,
        };
        windowHeightTextNode.AttachNode(windowSizeGridNode[1, 0]);

        var widthInputNode = new NumericInputNode {
            Size = windowSizeGridNode[0, 1].Size - new Vector2(4.0f, 4.0f),
            Position = new Vector2(2.0f, 2.0f),
            Value = (int)AddonConfig.WindowSize.X,
            OnValueUpdate = newValue => {
                AddonConfig.WindowSize = new Vector2(newValue, AddonConfig.WindowSize.Y);
                Task.Run(AddonConfig.Save);
            },
        };
        widthInputNode.AttachNode(windowSizeGridNode[0, 1]);

        var heightInputNode = new NumericInputNode {
            Size = windowSizeGridNode[1, 1].Size - new Vector2(4.0f, 4.0f),
            Position = new Vector2(2.0f, 2.0f),
            Value = (int)AddonConfig.WindowSize.Y,
            OnValueUpdate = newValue => {
                AddonConfig.WindowSize = new Vector2(AddonConfig.WindowSize.X, newValue);
                Task.Run(AddonConfig.Save);
            },
        };
        heightInputNode.AttachNode(windowSizeGridNode[1, 1]);

        var editNoteTextNode = new TextNode {
            Position = new Vector2(ContentStartPosition.X, windowSizeGridNode.Y + windowSizeGridNode.Height),
            Size = new Vector2(ContentSize.X, 40.0f),
            AlignmentType = AlignmentType.Center,
            FontSize = 12,
            LineSpacing = 14,
            TextColor = ColorHelper.GetColor(8),
            TextOutlineColor = ColorHelper.GetColor(7),
            TextFlags = TextFlags.Edge | TextFlags.AutoAdjustNodeSize,
            String = Strings.AddonConfig_ReloadHint,
        };
        editNoteTextNode.AttachNode(this);

        var additionalOptionsTextNode = new UnderlinedTextNode {
            Size = new Vector2(ContentSize.X, 28.0f),
            Position = new Vector2(ContentStartPosition.X, editNoteTextNode.Bounds.Bottom),
            String = Strings.AddonConfig_AdditionalOptions,
        };
        additionalOptionsTextNode.AttachNode(this);

        new CheckboxNode {
            Position = new Vector2(ContentStartPosition.X, additionalOptionsTextNode.Bounds.Bottom),
            Size = new Vector2(ContentSize.X, 24.0f),
            String = Strings.AddonConfig_DisableKeybindInCombat,
            IsChecked = AddonConfig.DisableInCombat,
            OnChecked = newValue => {
                AddonConfig.DisableInCombat = newValue;
                Task.Run(AddonConfig.Save);
            },
        }.AttachNode(this);
    }

    protected override unsafe void OnFinalize(AtkUnitBase* addon) {
        keybindModalCancellationSource?.Cancel();
        keybindModalCancellationSource?.Dispose();
        keybindModalCancellationSource = null;
        keybindTextNode = null;
        keybindEnableButtonNode = null;
        base.OnFinalize(addon);
    }

    private void OnKeybindToggleClicked() {
        if (keybindEnableButtonNode is null) return;
        if (keybindTextNode is null) return;

        AddonConfig.KeybindEnabled = !AddonConfig.KeybindEnabled;
        keybindEnableButtonNode.String = AddonConfig.KeybindEnabled ? Strings.Common_Disable : Strings.Common_Enable;
        keybindTextNode.MultiplyColor = AddonConfig.KeybindEnabled ? new Vector3(1.0f, 1.0f, 1.0f) : new Vector3(0.5f, 0.5f, 0.5f);
        Task.Run(AddonConfig.Save);
        OnConfigChanged?.Invoke(AddonConfig);
    }

    private async void OnEditKeybindClicked() {
        var cancellationToken = keybindModalCancellationSource?.Token ?? CancellationToken.None;

        try {
            var newKeybind = await KeybindConfigAddon.ShowAsync(AddonConfig.Keybind, cancellationToken);
            if (newKeybind is null) return;

            await IFramework.Get().Run(() => {
                AddonConfig.Keybind = newKeybind;
                Task.Run(AddonConfig.Save);

                keybindTextNode?.String = newKeybind.ToString();
                OnConfigChanged?.Invoke(AddonConfig);
            }, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
        }
        catch (Exception exception) {
            IPluginLog.Get().Error(exception, "Failed to update the keybind configuration.");
        }
    }

    private TextButtonNode? keybindEnableButtonNode;
    private TextNode? keybindTextNode;

    private CancellationTokenSource? keybindModalCancellationSource;
}
