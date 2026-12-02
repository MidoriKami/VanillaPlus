namespace VanillaPlus.Classes;

public class AprilFoolsCompatabilityModule : CompatibilityModule {

    public override bool ShouldLoadGameModification()
        => VanillaPlus.PluginInterface.AllowSeasonalEvents;

    public override string GetErrorMessage(string modificationName)
        => $"{modificationName}: Seasonal events are disabled in Dalamud settings. Use '/xlsettings' to change this setting.";
}
