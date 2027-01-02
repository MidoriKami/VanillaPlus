using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.Input;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Modal;
using Lumina.Extensions;
using Keybind = VanillaPlus.Classes.Keybind;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.Native.Addons;

public unsafe class KeybindConfigAddon : AbstractModalAddon<Keybind> {
    private CategoryTextNode? inputComboLabelNode;
    private HorizontalLineNode? topLineNode;
    private TextNode? currentComboTextNode;

    private CategoryTextNode? conflictsLabelNode;
    private HorizontalLineNode? conflictsLineNode;
    private ScrollingNode<VerticalListNode>? conflictsScrollableAreaNode;

    private HorizontalLineNode? buttonsLineNode;
    private TextButtonNode? confirmButtonNode;
    private TextButtonNode? clearButtonNode;
    private TextButtonNode? cancelButtonNode;

    private HashSet<VirtualKey> combo = [ VirtualKey.NO_KEY ];
    private readonly List<InputId> conflicts = [];

    [SetsRequiredMembers]
    private KeybindConfigAddon(Keybind initialKeybind) {
        InternalName = "KeybindConfig";
        Title = Strings.AddonConfig_KeybindWindowTitle;
        InitialKeybind = initialKeybind;
    }

    public required Keybind InitialKeybind { get; init; }

    public static Task<Keybind?> ShowAsync(Keybind initialKeybind, CancellationToken cancellationToken = default)
        => new KeybindConfigAddon(initialKeybind).ShowModalAsync(cancellationToken);

    protected override void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        base.OnSetup(addon, atkValueSpan);

        combo = [ .. InitialKeybind.Modifiers, InitialKeybind.Key ];

        SetWindowSize(500.0f, 333.0f);

        inputComboLabelNode = new CategoryTextNode {
            AlignmentType = AlignmentType.Left,
            Position = ContentStartPosition + new Vector2(0.0f, 10.0f),
            String = Strings.KeybindConfig_InputPrompt,
        };
        inputComboLabelNode.AttachNode(this);

        topLineNode = new HorizontalLineNode {
            Position = new Vector2(ContentStartPosition.X - 2.0f, inputComboLabelNode.Y + inputComboLabelNode.Height),
            Size = new Vector2(225.0f, 2.0f),
        };
        topLineNode.AttachNode(this);

        currentComboTextNode = new TextNode {
            Position = new Vector2(ContentStartPosition.X, topLineNode.Y + topLineNode.Height),
            Size = new Vector2(ContentSize.X, 75.0f),
            FontSize = 24,
            AlignmentType = AlignmentType.Center,
            String = Strings.KeybindConfig_CurrentPrompt,
        };
        currentComboTextNode.AttachNode(this);

        if (combo.Any(key => key is not VirtualKey.NO_KEY)) {
            currentComboTextNode.String = string.Join(" + ", combo);
        }

        conflictsLabelNode = new CategoryTextNode {
            AlignmentType = AlignmentType.Left,
            Position = new Vector2(ContentStartPosition.X, currentComboTextNode.Position.Y + currentComboTextNode.Height),
            String = Strings.KeybindConfig_ConflictsLabel,
        };
        conflictsLabelNode.AttachNode(this);

        conflictsLineNode = new HorizontalLineNode {
            Position = new Vector2(ContentStartPosition.X - 2.0f, conflictsLabelNode.Y + conflictsLabelNode.Height),
            Size = new Vector2(175.0f, 2.0f),
        };
        conflictsLineNode.AttachNode(this);

        conflictsScrollableAreaNode = new ScrollingNode<VerticalListNode> {
            ContentNode = {
                FitContents = true,
                InitialNodes = [
                    new CategoryTextNode {
                        String = Strings.KeybindConfig_NoConflicts,
                    },
                ],
            },
            Position = new Vector2(ContentStartPosition.X, conflictsLabelNode.Y + conflictsLabelNode.Height + 10.0f),
            Size = new Vector2(ContentSize.X, 90.0f),
            AutoHideScrollBar = true,
        };
        conflictsScrollableAreaNode.AttachNode(this);

        buttonsLineNode = new HorizontalLineNode {
            Position = new Vector2(ContentStartPosition.X - 2.0f, conflictsScrollableAreaNode.Y + conflictsScrollableAreaNode.Height),
            Size = new Vector2(ContentSize.X, 2.0f),
        };
        buttonsLineNode.AttachNode(this);

        confirmButtonNode = new TextButtonNode {
            Position = ContentStartPosition + new Vector2(0.0f, ContentSize.Y - 26.0f),
            Size = new Vector2(100.0f, 24.0f),
            String = Strings.Common_Confirm,
            OnClick = _ => {
                var newKeybind = new Keybind {
                    Key = combo.FirstOrNull(key => key.IsKey) ?? VirtualKey.NO_KEY,
                    Modifiers = [ .. combo.Where(key => key.IsModifier) ],
                };

                combo = [VirtualKey.NO_KEY];
                Complete(newKeybind);
            },
        };
        confirmButtonNode.AttachNode(this);

        clearButtonNode = new TextButtonNode {
            Position = ContentStartPosition + new Vector2(ContentSize.X / 2.0f - 100.0f / 2.0f, ContentSize.Y - 26.0f),
            Size = new Vector2(100.0f, 24.0f),
            String = "Clear",
            OnClick = _ => {
                var newKeybind = new Keybind {
                    Key = VirtualKey.NO_KEY,
                    Modifiers = [],
                };

                combo = [ VirtualKey.NO_KEY ];
                Complete(newKeybind);
            },
        };
        clearButtonNode.AttachNode(this);

        cancelButtonNode = new TextButtonNode {
            Position = ContentStartPosition + new Vector2(ContentSize.X - 100.0f, ContentSize.Y - 26.0f),
            Size = new Vector2(100.0f, 24.0f),
            String = Strings.Common_Cancel,
            OnClick = _ => Close(),
        };
        cancelButtonNode.AttachNode(this);

        System.KeyListener.OnKeyPressed += KeyPressed;
    }

    private void KeyPressed(VirtualKey pressedKey, bool isPressed) {
        if (conflictsScrollableAreaNode is null) return;
        if (currentComboTextNode is null) return;
        if (!IsOpen) return;
        if (!isPressed) return;

        combo.Clear();
        foreach (var key in IKeyState.Get().GetValidVirtualKeys()) {
            if (IKeyState.Get()[(int)key]) {
                combo.Add(key);
            }
        }

        currentComboTextNode.String = string.Join(" + ", combo);

        conflicts.Clear();
        var keybindSpan = UIInputData.Instance()->GetKeybindSpan();
        foreach (var index in Enumerable.Range(0, keybindSpan.Length)) {
            ref var keybind = ref keybindSpan[index];
            if (keybind.IsKeybindMatch(combo)) {
                conflicts.Add((InputId)index);
            }
        }

        var verticalListNode = conflictsScrollableAreaNode.ContentNode;

        verticalListNode.Clear();

        if (conflicts.Count == 0) {
            verticalListNode.AddNode(new CategoryTextNode {
                String = Strings.KeybindConfig_NoConflicts,
            });
        }
        else {
            verticalListNode.AddNode(conflicts.Select(conflict => new CategoryTextNode {
                String = conflict.ToString(),
            }));
        }
        verticalListNode.UpdateLayout();
        conflictsScrollableAreaNode.UpdateLayout();

        IKeyState.Get().ResetKeyCombo(combo);
    }

    protected override void OnFinalize(AtkUnitBase* addon) {
        System.KeyListener.OnKeyPressed -= KeyPressed;
        base.OnFinalize(addon);
    }
}
