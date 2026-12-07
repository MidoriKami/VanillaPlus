using System.Threading;
using VanillaPlus.Enums;

namespace VanillaPlus.Classes;

public class LoadedModification(GameModification modification, LoadedState state = LoadedState.Unknown) {
    public GameModification Modification { get; set; } = modification;
    public LoadedState State { get; set; } = state;
    public string ErrorMessage { get; set; } = string.Empty;
    public CancellationTokenSource CancellationTokenSource { get; set; } = new();

    public string ClassName => Modification.ClassName;
}
