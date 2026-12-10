using System;
using System.Collections.Generic;

namespace VanillaPlus.DevFeatures.DebugProfiler;

#if DEBUG
internal sealed class TaskTiming {
    private const int MaxSamples = 1000;
    private readonly Queue<double> samples = new(MaxSamples);
    private double totalMicroseconds;

    public double LastMicroseconds { get; private set; }

    public double AverageMicroseconds
        => samples.Count is 0 ? 0.0 : totalMicroseconds / samples.Count;

    public double LongestMicroseconds {
        get {
            var longestMicroseconds = 0.0;

            foreach (var sample in samples) {
                longestMicroseconds = Math.Max(longestMicroseconds, sample);
            }

            return longestMicroseconds;
        }
    }

    public void Record(double elapsedMicroseconds) {
        samples.Enqueue(elapsedMicroseconds);
        totalMicroseconds += elapsedMicroseconds;

        if (samples.Count > MaxSamples) {
            totalMicroseconds -= samples.Dequeue();
        }

        LastMicroseconds = elapsedMicroseconds;
    }
}
#endif
