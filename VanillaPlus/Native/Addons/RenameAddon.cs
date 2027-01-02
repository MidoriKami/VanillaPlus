using System;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Modal;
using Lumina.Text.ReadOnly;
using KamiToolKit.UI.Nodes.Components;

namespace VanillaPlus.Native.Addons;

public sealed class RenameAddon : AbstractModalAddon<string> {
    private TextInputNode? inputNode;
    private TextButtonNode? confirmButton;
    private TextButtonNode? cancelButton;

    [SetsRequiredMembers]
    private RenameAddon(string defaultString, string placeholderString) {
        Title = "Rename";
        InternalName = "CustomRename";
        DefaultString = defaultString;
        PlaceholderString = placeholderString;
        AutoSelectAll = true;
        Size = new Vector2(325.0f, 135.0f);
        DepthLayer = 6;
    }

    public static Task<string?> ShowAsync(CancellationToken cancellationToken = default, string defaultString = "", string placeholderString = "")
        => new RenameAddon(defaultString, placeholderString).ShowModalAsync(cancellationToken);

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        base.OnSetup(addon, atkValueSpan);

        SetWindowSize(Size);

        inputNode = new TextInputNode {
            Position = ContentStartPosition + new Vector2(0.0f, ContentPadding.Y),
            Size = new Vector2(ContentSize.X, 28.0f),
            PlaceholderString = PlaceholderString,
            String = DefaultString,
            AutoSelectAll = AutoSelectAll,
            OnInputReceived = s => {
                if (IsInputValid is not null) {
                    inputNode!.IsError = !IsInputValid(s.ToString());
                }
            },
            OnInputComplete = _ => OnConfirm(),
        };
        inputNode.AttachNode(this);

        var buttonSize = new Vector2(100.0f, 24.0f);
        var targetYPos = ContentSize.Y - buttonSize.Y + ContentStartPosition.Y;

        confirmButton = new TextButtonNode {
            Position = new Vector2(ContentStartPosition.X, targetYPos),
            Size = buttonSize,
            String = Strings.Common_Confirm,
            OnClick = _ => OnConfirm(),
        };
        confirmButton.AttachNode(this);

        cancelButton = new TextButtonNode {
            Position = new Vector2(ContentSize.X - buttonSize.X + ContentPadding.X, targetYPos),
            Size = buttonSize,
            String = Strings.Common_Cancel,
            OnClick = _ => Close(),
        };
        cancelButton.AttachNode(this);

        inputNode.SetFocus();
    }

    private void OnConfirm() {
        if (inputNode is null) return;

        Complete(inputNode.String.ToString());
    }

    public string PlaceholderString { get; set; }
    public string DefaultString { get; set; }
    public bool AutoSelectAll { get; set; }
    public Func<ReadOnlySeString, bool>? IsInputValid { get; set; }
}
