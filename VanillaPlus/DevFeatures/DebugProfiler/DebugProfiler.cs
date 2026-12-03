// ReSharper disable RedundantUnsafeContext

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using Dalamud.Utility.Signatures;
using FFXIVClientStructs.FFXIV.Client.System.Framework;
using KamiToolKit.Controls.Builders;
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

    [Signature("40 57 48 83 EC ?? 48 8B 49 ?? 48 8B FA 48 85 C9 74 ?? 48 89 5C 24", DetourName = nameof(OnExecuteTask))]
    private Hook<TaskManager.RootTask.Delegates.Execute>? executeTaskHook;

    private int hitchThreshold = 50000;

    private Stopwatch taskTime = new();

    private readonly Dictionary<nint, string> taskNames = new() {
        [0xD3670] = "Begin",
        [0xD38F0] = "Draw2DBegin",
        [0xD3930] = "UpdateInputDevice",
        [0xD3B70] = "UpdateInputUI",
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

    public override async Task OnEnableAsync() {
        await IFramework.Get().Run(() => {
            IGameInteropProvider.Get().InitializeFromAttributes(this);
        });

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
            if (elapsedMicroseconds < hitchThreshold) return;

            IPluginLog.Get().Warning($"Framework.Tick | Task: {taskName,-40} | Duration: {elapsedMicroseconds,6:F0} μs");
        }
        catch (Exception e) {
            IPluginLog.Get().Exception(e);
        }
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Row("Hitch Threshold (μs)", configBuilder => configBuilder
            .InputInt(hitchThreshold, 50, 50000, newValue => hitchThreshold = newValue)
        );

    private unsafe string? GetTaskName(TaskManager.RootTask* task) {
        if (task is null) return null;
        if (task->Func is not null) return GetTaskName((IntPtr) task->Func);
        if (task->Next is not null) return GetTaskName((IntPtr) task->Next->Func);

        return null;
    }

    private string? GetTaskName(nint functionAddress) {
        if (functionAddress == nint.Zero) return null;

        var gameBaseAddress = Process.GetCurrentProcess().MainModule!.BaseAddress;
        var relativeAddress = functionAddress - gameBaseAddress;

        return taskNames.TryGetValue(relativeAddress, out var taskName) ? taskName : $"Unknown task at RVA {relativeAddress:X}";
    }
}
#endif
