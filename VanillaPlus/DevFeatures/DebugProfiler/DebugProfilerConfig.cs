 using System.Collections.Generic;
using VanillaPlus.Classes;

namespace VanillaPlus.DevFeatures.DebugProfiler;

public class DebugProfilerConfig : GameModificationConfig<DebugProfilerConfig> {
    protected override string FileName => "DebugProfiler";

    public int HitchThreshold = 50000;
    public Dictionary<string, bool> TaskHitchLogging = [];
}
