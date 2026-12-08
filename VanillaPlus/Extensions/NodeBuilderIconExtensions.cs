using System;
using System.Numerics;
using Dalamud.Plugin.Services;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using Lumina.Text.ReadOnly;
using VanillaPlus;

namespace VanillaPlus.Extensions;

/// <summary>
/// Extension methods for adding icon controls to a <see cref="NodeBuilder"/>.
/// </summary>
public static class NodeBuilderIconExtensions {
    extension(NodeBuilder builder) {
        /// <summary>
        /// Adds the icon selection layout used by the configuration addon.
        /// </summary>
        public NodeBuilder IconSelect(ReadOnlySeString label, uint initialIcon, Action<uint> onIconChanged, out ResNode node, Action<INode>? configure = null)
            => builder.AddNode(node = CreateIconSelectNode(label, initialIcon, onIconChanged, out _, out _, configure));

        /// <summary>
        /// Adds the icon selection layout used by the configuration addon.
        /// </summary>
        public NodeBuilder IconSelect(ReadOnlySeString label, uint initialIcon, Action<uint> onIconChanged, out ResNode node, out IconImageNode iconImageNode, Action<INode>? configure = null)
            => builder.AddNode(node = CreateIconSelectNode(label, initialIcon, onIconChanged, out iconImageNode, out _, configure));

        /// <summary>
        /// Adds the icon selection layout used by the configuration addon.
        /// </summary>
        public NodeBuilder IconSelect(ReadOnlySeString label, uint initialIcon, Action<uint> onIconChanged, Action<INode>? configure = null)
            => builder.IconSelect(label, initialIcon, onIconChanged, out _, configure);

        /// <summary>
        /// Adds an icon selector with a row of predefined icon options.
        /// </summary>
        public NodeBuilder IconMultiSelect(ReadOnlySeString label, uint initialIcon, Action<uint> onIconChanged, params uint[] options) {
            var iconSelectNode = CreateIconSelectNode(label, initialIcon, onIconChanged, out var previewNode, out var iconIdInputNode);
            var multiSelectBuilder = new NodeBuilder<VerticalListNode>();
            var multiSelectNode = multiSelectBuilder.Build();
            multiSelectNode.FitContents = true;
            multiSelectNode.ItemSpacing = 4.0f;
            multiSelectNode.LayoutFill = LayoutFill.Disabled;
            multiSelectNode.StretchWidth = true;

            multiSelectBuilder.AddNode(iconSelectNode);

            if (options.Length > 0) {
                multiSelectBuilder
                    .Text("Presets", textNode => textNode.FontSize = 14)
                    .HorizontalList(optionsBuilder => {
                        foreach (var option in options) {
                            optionsBuilder.IconButton(option, () => {
                                previewNode.IconId = option;
                                iconIdInputNode.SetValueSilent((int)option);
                                onIconChanged(option);
                            }, button => button.Size = new Vector2(48.0f, 48.0f));
                        }
                    }, out var optionsRow, row => row.Height = 48.0f);
                optionsRow.ItemSpacing = 6.0f;
            }

            return builder.AddNode(multiSelectNode);
        }
    }

    private static ResNode CreateIconSelectNode(ReadOnlySeString label, uint initialIcon, Action<uint> onIconChanged, out IconImageNode iconImageNode, out NumericInputNode iconIdInputNode, Action<INode>? configure = null) {
        var node = new ResNode {
            Size = new Vector2(200.0f, 100.0f),
        };

        var labelNode = new TextNode {
            Position = new Vector2(60.0f, 0.0f),
            Size = new Vector2(140.0f, 24.0f),
            String = label,
        };
        labelNode.AttachNode(node);

        var previewNode = new IconImageNode {
            Position = new Vector2(0.0f, 26.0f),
            Size = new Vector2(48.0f, 48.0f),
            IconId = initialIcon,
        };
        iconImageNode = previewNode;
        previewNode.AttachNode(node);

        var iconIdLayoutNode = new VerticalListNode {
            Position = new Vector2(60.0f, 26.0f),
            Size = new Vector2(140.0f, 44.0f),
            ItemSpacing = 2.0f,
        };
        iconIdLayoutNode.AddNode(new TextNode {
            Size = new Vector2(140.0f, 16.0f),
            String = "Icon ID",
        });

        var inputNode = new NumericInputNode {
            Size = new Vector2(140.0f, 24.0f),
            Value = (int)initialIcon,
            OnValueUpdate = value => {
                previewNode.IconId = (uint)value;
                onIconChanged((uint)value);
            },
        };
        iconIdInputNode = inputNode;
        iconIdLayoutNode.AddNode(inputNode);
        iconIdLayoutNode.AttachNode(node);

        var openIconDataButton = new TextButtonNode {
            Position = new Vector2(60.0f, 74.0f),
            Size = new Vector2(140.0f, 24.0f),
            String = "Browse Icons",
            OnClick = () => ICommandManager.Get().ProcessCommand("/xldata icons"),
        };
        openIconDataButton.AttachNode(node);

        configure?.Invoke(node);

        return node;
    }
}
