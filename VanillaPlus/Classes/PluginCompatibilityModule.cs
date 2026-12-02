namespace VanillaPlus.Classes;

public class PluginCompatibilityModule(params string[] pluginNames) : CompatibilityModule {

    private string erroringPluginName = string.Empty;

    public override bool ShouldLoadGameModification() {
        foreach (var pluginName in pluginNames) {
            if (IsPluginLoaded(pluginName)) {
                erroringPluginName = pluginName;
                return false;
            }
        }

        return true;
    }

    public override string GetErrorMessage(string modificationName)
        => Strings.CompatibilityModule_ActivePluginMessage.Format(modificationName, erroringPluginName);
}
