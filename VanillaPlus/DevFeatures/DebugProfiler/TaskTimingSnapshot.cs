namespace VanillaPlus.DevFeatures.DebugProfiler;

#if DEBUG
internal readonly record struct TaskTimingSnapshot(
    string Name,
    double LastMicroseconds,
    double LongestMicroseconds,
    double AverageMicroseconds
);
#endif
