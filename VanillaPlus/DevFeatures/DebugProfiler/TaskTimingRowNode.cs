using System;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;

namespace VanillaPlus.DevFeatures.DebugProfiler;

#if DEBUG
internal sealed class TaskTimingRowNode : ListItemNode<TaskTimingSnapshot>, IListItemNode {
    private TextNode methodTextNode = null!;
    private TextNode lastTextNode = null!;
    private TextNode longestTextNode = null!;
    private TextNode averageTextNode = null!;
    private readonly VerticalListNode rowLayout;

    public static float ItemHeight => 24.0f;

    public TaskTimingRowNode() {
        rowLayout = NativeUiBuilder.Create(builder => builder
            .RatioSplit([0.48f, 0.17f, 0.17f, 0.18f], configure: configure => {
                    configure.ShowSeparators = false;
                    configure.FitContents = false;
                },
                methodBuilder => methodBuilder.Text(string.Empty, out methodTextNode, configure => configure.AlignmentType = AlignmentType.Left),
                lastBuilder => lastBuilder.Text(string.Empty, out lastTextNode, configure => configure.AlignmentType = AlignmentType.Center),
                longestBuilder => longestBuilder.Text(string.Empty, out longestTextNode, configure => configure.AlignmentType = AlignmentType.Center),
                averageBuilder => averageBuilder.Text(string.Empty, out averageTextNode, configure => configure.AlignmentType = AlignmentType.Center))
        ) as VerticalListNode ?? throw new InvalidOperationException("Profiler row layout was not created.");

        rowLayout.LayoutFill = LayoutFill.Both;
        rowLayout.AttachNode(this);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();
        rowLayout.Size = Size;
    }

    protected override void SetNodeData(TaskTimingSnapshot itemData) {
        methodTextNode.String = itemData.Name;
        lastTextNode.String = FormatMilliseconds(itemData.LastMicroseconds);
        longestTextNode.String = FormatMilliseconds(itemData.LongestMicroseconds);
        averageTextNode.String = FormatMilliseconds(itemData.AverageMicroseconds);
    }

    private static string FormatMilliseconds(double microseconds)
        => $"{microseconds / 1000.0:F4}ms";
}
#endif
