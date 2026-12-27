using VanillaPlus.Classes;

namespace VanillaPlus.Features.DoTHelper;

public class DoTHelperConfig : GameModificationConfig<DoTHelperConfig> {
    protected override string FileName => "DoTHelper";

    public bool ShowTextCountdown;
}
