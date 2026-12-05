// ReSharper disable RedundantUnsafeContext

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using Dalamud.Utility.Signatures;
using FFXIVClientStructs.FFXIV.Client.System.Framework;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes.Components;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using Task = System.Threading.Tasks.Task;

namespace VanillaPlus.DevFeatures.DebugProfiler;

#if DEBUG
/// <summary>
/// Debug Game Modification for use with playing around with ideas, DO NOT commit changes to this file
/// </summary>
public class DebugProfiler : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = "Debug Profiler",
        Description = "A module for profiling the native game tick for hitches.",
        Type = ModificationType.Debug,
        Authors = ["YourNameHere"],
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

    [Signature("40 57 48 83 EC ?? 48 8B 49 ?? 48 8B FA 48 85 C9 74 ?? 48 89 5C 24", DetourName = nameof(OnExecuteTask))]
    private Hook<TaskManager.RootTask.Delegates.Execute>? executeTaskHook;

    private DebugProfilerConfig config = new();
    private Stopwatch taskTime = new();

    public override async Task OnEnableAsync() {
        config = await DebugProfilerConfig.Load();

        await IGameInteropProvider.Get().InitializeFromAttributesAsync(this);

        if (executeTaskHook is not null) {
            await executeTaskHook.EnableAsync();
        }

        taskTime = new Stopwatch();
    }

    public override async Task OnDisableAsync() {
        await executeTaskHook.DisposeAsync();
        executeTaskHook = null;
    }

    private unsafe void OnExecuteTask(TaskManager.RootTask* thisPtr, void* userData) {
        try {
            taskTime.Restart();
        }
        catch (Exception e) {
            IPluginLog.Get().Exception(e);
        }

        executeTaskHook!.Original(thisPtr, userData);

        try {
            var taskName = GetTaskName(thisPtr);
            var elapsedMicroseconds = taskTime.Elapsed.TotalMicroseconds;

            if (taskName is null) return;
            if (elapsedMicroseconds < config.HitchThreshold) return;
            if (config.TaskHitchLogging.TryGetValue(taskName, out var shouldLog) && !shouldLog) return;

            IPluginLog.Get().Warning($"TaskRoot.Execute | Task: {taskName,-40} | Duration: {elapsedMicroseconds,6:F0} μs");
        }
        catch (Exception e) {
            IPluginLog.Get().Exception(e);
        }
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) {
        var taskCheckboxes = new List<CheckboxNode>();

        nodeBuilder.VerticalList(configBuilder => configBuilder
            .Row("Hitch Threshold (μs)", thresholdBuilder => thresholdBuilder
                .InputInt(config.HitchThreshold, 50, 50000, newValue => {
                    config.HitchThreshold = newValue;
                    config.Save();
                })
            )
            .Spacer(10.0f)
            .HorizontalList(
                buttonBuilder => buttonBuilder
                    .TextButton("Enable All", () => SetAllTaskHitchLogging(true, taskCheckboxes))
                    .TextButton("Disable All", () => SetAllTaskHitchLogging(false, taskCheckboxes)),
                configure => configure.Height = 24.0f
            )
            .Spacer(10.0f)
            .Scrolling(taskListBuilder => taskListBuilder
                .BuildAction(builder => {
                    foreach (var taskName in TaskNames.Values) {
                        AddTaskHitchCheckbox(builder, taskName, taskCheckboxes);
                    }

                    AddTaskHitchCheckbox(builder, "Other", taskCheckboxes);
                })
            ),
            configure => {
                configure.LayoutFill = LayoutFill.Both;
                configure.StretchWidth = true;
            }
        );
    }

    private void AddTaskHitchCheckbox(NodeBuilder builder, string taskName, List<CheckboxNode> taskCheckboxes) {
        var shouldLog = !config.TaskHitchLogging.TryGetValue(taskName, out var enabled) || enabled;

        builder.Checkbox(taskName, shouldLog, newValue => {
            config.TaskHitchLogging[taskName] = newValue;
            config.Save();
        }, out var checkbox);

        taskCheckboxes.Add(checkbox);
    }

    private void SetAllTaskHitchLogging(bool shouldLog, List<CheckboxNode> taskCheckboxes) {
        foreach (var taskName in TaskNames.Values) {
            config.TaskHitchLogging[taskName] = shouldLog;
        }

        config.TaskHitchLogging["Other"] = shouldLog;

        foreach (var checkbox in taskCheckboxes) {
            checkbox.SetValueSilent(shouldLog);
        }

        config.Save();
    }

    private static unsafe string? GetTaskName(TaskManager.RootTask* task) {
        if (task is null) return GetTaskName((IntPtr) task->Func);
        if (task->Next is not null) return GetTaskName((IntPtr) task->Next->Func);

        return null;
    }

    private static string? GetTaskName(nint functionAddress) {
        if (functionAddress == nint.Zero) return null;

        var gameBaseAddress = Process.GetCurrentProcess().MainModule!.BaseAddress;
        var relativeAddress = functionAddress - gameBaseAddress;

        return TaskNames.GetValueOrDefault(relativeAddress, $"Other 0x{relativeAddress}");
    }
}
#endif
