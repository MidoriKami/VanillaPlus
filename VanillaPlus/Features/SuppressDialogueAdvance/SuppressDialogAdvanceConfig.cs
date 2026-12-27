using VanillaPlus.Classes;

namespace VanillaPlus.Features.SuppressDialogueAdvance;

public class SuppressDialogAdvanceConfig : GameModificationConfig<SuppressDialogAdvanceConfig> {
    protected override string FileName => "SuppressDialogAdvance";

    public bool ApplyOnlyInCutscenes = true;
}
