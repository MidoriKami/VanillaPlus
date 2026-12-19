using System.Collections.Generic;
using VanillaPlus.Classes;

namespace VanillaPlus.Features.DotDurationOnActions;

public class DoTHelperData : GameModificationData<DoTHelperData> {
    protected override string FileName => "DoTHelper";

    public string GameVersion = string.Empty;
    public Dictionary<uint, LearnedStatusData> LearnedStatuses = [];
}

public readonly record struct LearnedStatusData(uint ActionId, float Duration);
