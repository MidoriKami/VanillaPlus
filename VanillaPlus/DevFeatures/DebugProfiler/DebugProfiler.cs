using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using Dalamud.Utility.Signatures;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.FFXIV.Client.System.Framework;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using Lumina.Text.ReadOnly;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using Task = System.Threading.Tasks.Task;

namespace VanillaPlus.DevFeatures.DebugProfiler;

#if DEBUG
public class DebugProfiler : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = "Debug Profiler",
        Description = "Displays profiling data for the game's native task functions.",
        Type = ModificationType.Debug,
        Authors = ["MidoriKami"],
    };

    private static readonly Dictionary<nint, string> TaskNames = new() {
        [0xD3670] = "Begin",
        [0xD38F0] = "Draw2DBegin",
        [0xD3930] = "UpdateInputDevice",
        [0xD3B70] = "UpdateInputUi",
        [0xD3D30] = "InputDeviceApply",
        [0xD3E90] = "UpdateCamera",
        [0xD3EB0] = "UpdateNetwork",
        [0xD4050] = "IntervalFrameworkBegin",
        [0xD41B0] = "IntervalEnd",
        [0xD4210] = "UpdateGraphicsScene",
        [0xD4250] = "PostUpdateGraphicsScene",
        [0xD4270] = "UpdateGraphicsRender",
        [0xD4290] = "RenderGraphicsRender",
        [0xD42B0] = "UpdateHavokAnimation",
        [0xD4330] = "UpdateBonePhysics",
        [0xD43B0] = "UpdateLookAtIk",
        [0xD4410] = "OnNeededWorldMatrixOfCurrentFrame",
        [0xD4430] = "LayoutWorld",
        [0xD4440] = "HousingEvent",
        [0xD4450] = "ResourceManager",
        [0xD4460] = "UpdateGame",
    };

    private static readonly nint GameBaseAddress = Process.GetCurrentProcess().MainModule!.BaseAddress;

    [Signature("40 57 48 83 EC ?? 48 8B 49 ?? 48 8B FA 48 85 C9 74 ?? 48 89 5C 24", DetourName = nameof(OnExecuteTask))]
    private Hook<TaskManager.RootTask.Delegates.Execute>? executeTaskHook;

    private readonly Lock timingsLock = new();
    private readonly Dictionary<string, TaskTiming> timings = [];
    private ListNode<TaskTimingSnapshot, TaskTimingRowNode>? timingListNode;
    private TextButtonNode? methodSortButtonNode;
    private TextButtonNode? lastSortButtonNode;
    private TextButtonNode? longestSortButtonNode;
    private TextButtonNode? averageSortButtonNode;
    private string searchText = string.Empty;
    private SortColumn sortColumn = SortColumn.Average;

    public override async Task OnEnableAsync() {
        await IGameInteropProvider.Get().InitializeFromAttributesAsync(this);

        if (executeTaskHook is not null) {
            await executeTaskHook.EnableAsync();
        }
    }

    public override async Task OnDisableAsync() {
        if (executeTaskHook is not null) {
            await executeTaskHook.DisposeAsync();
            executeTaskHook = null;
        }
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) {
        searchText = string.Empty;

        var configUi = NativeUiBuilder.Create(builder => builder
            .HorizontalList(headerBuilder => headerBuilder
                .TextButton("Reset", ResetTimings),
                configure => configure.Height = 24.0f)
            .Search(OnSearchInputReceived, out _)
            .RatioSplit([0.48f, 0.17f, 0.17f, 0.18f], configure: configure => {
                    configure.ShowSeparators = false;
                    configure.FitContents = true;
                },
                methodBuilder => methodBuilder
                    .TextButton("Method", () => SetSortColumn(SortColumn.Method), out methodSortButtonNode, configure => configure.AlignmentType = AlignmentType.Left),
                lastBuilder => lastBuilder
                    .TextButton("Last", () => SetSortColumn(SortColumn.Last), out lastSortButtonNode, configure => configure.AlignmentType = AlignmentType.Center),
                longestBuilder => longestBuilder
                    .TextButton("Longest", () => SetSortColumn(SortColumn.Longest), out longestSortButtonNode, configure => configure.AlignmentType = AlignmentType.Center),
                averageBuilder => averageBuilder
                    .TextButton("Average", () => SetSortColumn(SortColumn.Average), out averageSortButtonNode, configure => configure.AlignmentType = AlignmentType.Center))
            .List([], out timingListNode, configure => {
                configure.AutoResetScroll = false;
                configure.EnableSelection = false;
                configure.ItemSpacing = 1.0f;
            })
        );

        nodeBuilder.AddNode((NodeBase)configUi);
        UpdateConfigUi();
    }

    public override void UpdateConfigUi() {
        var filteredSnapshot = GetTimingSnapshot()
            .Where(timing => timing.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase));

        var snapshot = sortColumn switch {
            SortColumn.Method => filteredSnapshot.OrderBy(timing => timing.Name, StringComparer.OrdinalIgnoreCase),
            SortColumn.Last => filteredSnapshot.OrderByDescending(timing => timing.LastMicroseconds).ThenBy(timing => timing.Name, StringComparer.OrdinalIgnoreCase),
            SortColumn.Longest => filteredSnapshot.OrderByDescending(timing => timing.LongestMicroseconds).ThenBy(timing => timing.Name, StringComparer.OrdinalIgnoreCase),
            _ => filteredSnapshot.OrderByDescending(timing => timing.AverageMicroseconds).ThenBy(timing => timing.Name, StringComparer.OrdinalIgnoreCase),
        };

        UpdateSortButtonLabels();

        timingListNode?.Options = [
            .. snapshot,
        ];
    }

    public override void UnloadConfigUi() {
        timingListNode = null;
        methodSortButtonNode = null;
        lastSortButtonNode = null;
        longestSortButtonNode = null;
        averageSortButtonNode = null;
    }

    private void OnSearchInputReceived(ReadOnlySeString input) {
        searchText = input.ToString();
        UpdateConfigUi();
    }

    private void SetSortColumn(SortColumn column) {
        sortColumn = column;
        UpdateConfigUi();
    }

    private void UpdateSortButtonLabels() {
        methodSortButtonNode?.String = GetSortButtonLabel("Method", SortColumn.Method);
        lastSortButtonNode?.String = GetSortButtonLabel("Last", SortColumn.Last);
        longestSortButtonNode?.String = GetSortButtonLabel("Longest", SortColumn.Longest);
        averageSortButtonNode?.String = GetSortButtonLabel("Average", SortColumn.Average);
    }

    private string GetSortButtonLabel(string label, SortColumn column) {
        if (sortColumn != column) return label;

        var sortDirection = column is SortColumn.Method ? "▲" : "▼";
        return $"{label} {sortDirection}";
    }

    private unsafe void OnExecuteTask(TaskManager.RootTask* thisPtr, void* userData) {
        var startTimestamp = Stopwatch.GetTimestamp();

        try {
            executeTaskHook!.Original(thisPtr, userData);
        }
        finally {
            try {
                var taskName = GetTaskName(thisPtr);

                if (taskName is not null) {
                    var elapsedMicroseconds = Stopwatch.GetElapsedTime(startTimestamp).TotalMicroseconds;
                    RecordTiming(taskName, elapsedMicroseconds);
                }
            }
            catch (Exception e) {
                IPluginLog.Get().Exception(e);
            }
        }
    }

    private void RecordTiming(string taskName, double elapsedMicroseconds) {
        using var scope = timingsLock.EnterScope();

        if (!timings.TryGetValue(taskName, out var timing)) {
            timing = new TaskTiming();
            timings[taskName] = timing;
        }

        timing.Record(elapsedMicroseconds);
    }

    private TaskTimingSnapshot[] GetTimingSnapshot() => [
        .. timings.Select(pair => new TaskTimingSnapshot(
            pair.Key,
            pair.Value.LastMicroseconds,
            pair.Value.LongestMicroseconds,
            pair.Value.AverageMicroseconds
        )),
    ];

    private void ResetTimings() {
        using var scope = timingsLock.EnterScope();
        timings.Clear();
    }

    private static unsafe string? GetTaskName(TaskManager.RootTask* task) {
        if (task is null) return null;
        if (task->Next is not null) return GetTaskName((nint) task->Next->Func);

        return null;
    }

    private static string? GetTaskName(nint functionAddress) {
        if (functionAddress == nint.Zero) return null;

        var relativeAddress = functionAddress - GameBaseAddress;

        if (TaskNames.TryGetValue(relativeAddress, out var taskName)) return taskName;

        return $"Other 0x{relativeAddress}";
    }

    private enum SortColumn {
        Method,
        Last,
        Longest,
        Average,
    }
}
#endif
