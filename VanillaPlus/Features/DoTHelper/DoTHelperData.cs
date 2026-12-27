using System.Collections.Generic;
using VanillaPlus.Classes;

namespace VanillaPlus.Features.DotDurationOnActions;

public class DoTHelperData : GameModificationData<DoTHelperData> {
    protected override string FileName => "DoTHelper";

    public string GameVersion = string.Empty;
    public Dictionary<uint, HashSet<uint>> ActionStatuses = [];
    public Dictionary<uint, float> StatusDurations = [];
}
