using System.Collections.Generic;
using VanillaPlus.Classes;

namespace VanillaPlus.DevFeatures.DebugHitchDetector;

public class DebugProfilerConfig : GameModificationConfig<DebugProfilerConfig> {
    protected override string FileName => "DebugHitchDetector";

    public int HitchThreshold = 50000;
    public Dictionary<string, bool> TaskHitchLogging = [];
}
