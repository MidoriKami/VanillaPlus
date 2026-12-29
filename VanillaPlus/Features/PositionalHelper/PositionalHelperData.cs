using System.Collections.Generic;
using VanillaPlus.Classes;

namespace VanillaPlus.Features.PositionalHelper;

public class PositionalHelperData : GameModificationData<PositionalHelperData> {
    protected override string FileName => "PositionalHelper";

    public string GameVersion = string.Empty;

    // Action Level : ( ActionId : Positional Data )
    public Dictionary<int, Dictionary<uint, PositionalData>> PotencyData = [];
}

public class PositionalData {
    public HashSet<int> UncomboPotencyValues = [];
    public HashSet<int> ComboedPotencyValues = [];
}
