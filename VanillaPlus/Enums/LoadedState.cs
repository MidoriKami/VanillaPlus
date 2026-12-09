namespace VanillaPlus.Enums;

public enum LoadedState {
    Unknown,
    Enabled,
    Disabled,
    Errored,
    CompatError,
    ForceDisabled,
}

public static class LoadedStateExtensions {
    extension(LoadedState state) {
        public bool IsTrouble
            => state is LoadedState.Errored or LoadedState.CompatError or LoadedState.ForceDisabled;

        public string ErrorString => state switch {
            LoadedState.CompatError => Strings.ModuleInfo_CompatibilityErrorLabel,
            LoadedState.Errored => Strings.ModuleInfo_LoadUnloadErrorLabel,
            LoadedState.ForceDisabled => Strings.ModuleInfo_DeveloperDisabledLabel,
            _ => state.ToString(),
        };
    }
}
