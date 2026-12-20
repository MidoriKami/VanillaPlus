using VanillaPlus.Classes;

namespace VanillaPlus.Features.BiggerShops;

public class BiggerShopsConfig : GameModificationConfig<BiggerShopsConfig> {
    protected override string FileName => "BiggerShops";

    public int AdditionalHeight = 300;
}
