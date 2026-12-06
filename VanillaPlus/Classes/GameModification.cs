using System;
using System.Linq;
using System.Threading.Tasks;
using KamiToolKit.Controls.Builders;

namespace VanillaPlus.Classes;

public abstract class GameModification {
    public abstract ModificationInfo ModificationInfo { get; }

    public abstract Task OnEnableAsync();
    public abstract Task OnDisableAsync();

    public Action? OpenConfigAction { get; set; } // todo: remove this use NodeBuilderOverload

    /// <summary>
    /// Overridable function that when overriden allows you to build a custom config tab.
    /// </summary>
    public virtual void BuildConfigUi(NodeBuilder nodeBuilder) { }

    /// <summary>
    /// Function is called when the config ui is unloaded.
    /// </summary>
    public virtual void UnloadConfigUi() { }

    public string Name => LongName.Split(".").Last();
    private string LongName => GetType().ToString();
}
