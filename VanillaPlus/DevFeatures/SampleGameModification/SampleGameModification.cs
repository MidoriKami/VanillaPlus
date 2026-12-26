using System.Threading.Tasks;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.DevFeatures.SampleGameModification;

// Template GameModification for more easily creating your own, can copy this entire folder and rename it.
public class SampleGameModification : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_SampleGameModification,
        Description = Strings.ModificationDescription_SampleGameModification,
        // ImageName = "SampleGameModification.png",
        // IsExperimental = true,
        Type = ModificationType.Hidden,
        Authors = ["YourNameHere"],
    };

    public override Task OnEnableAsync() {

        return Task.CompletedTask;
    }

    public override Task OnDisableAsync() {

        return Task.CompletedTask;
    }
}
