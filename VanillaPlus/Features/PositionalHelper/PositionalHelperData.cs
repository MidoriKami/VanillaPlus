using System.Collections.Generic;
using VanillaPlus.Classes;

namespace VanillaPlus.Features.PositionalHelper;

public class PositionalHelperData : GameModificationData<PositionalHelperData> {
    protected override string FileName => "PositionalHelper";

    public string GameVersion = string.Empty;

    public Dictionary<uint, PositionalSide> PositionalActions = [];
}
