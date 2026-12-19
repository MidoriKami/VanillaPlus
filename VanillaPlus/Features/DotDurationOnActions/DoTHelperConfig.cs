using VanillaPlus.Classes;

namespace VanillaPlus.Features.DotDurationOnActions;

public class DoTHelperConfig : GameModificationConfig<DoTHelperConfig> {
    protected override string FileName => "DoTHelper";

    public bool ShowTextCountdown;
}
