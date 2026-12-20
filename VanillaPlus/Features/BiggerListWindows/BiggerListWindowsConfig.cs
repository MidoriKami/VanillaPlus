using VanillaPlus.Classes;

namespace VanillaPlus.Features.BiggerListWindows;

public class BiggerListWindowsConfig : GameModificationConfig<BiggerListWindowsConfig> {
    protected override string FileName => "BiggerListWindows";

    public int AdditionalHeight = 300;
}
