using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KamiToolKit.Controls.Builders;

namespace VanillaPlus.Classes;

public abstract class GameModification {
    public abstract ModificationInfo ModificationInfo { get; }

    public CancellationToken CancellationToken { get; set; }

    public abstract Task OnEnableAsync();

    public abstract Task OnDisableAsync();

    public Action? OpenConfigAction { get; set; } // todo: remove this use NodeBuilderOverload

    /// <summary>
    /// Overridable function that when overriden allows you to build a custom config tab.
    /// </summary>
    public virtual void BuildConfigUi(NodeBuilder nodeBuilder) { }

    /// <summary>
    /// Overridable function called each frame while the modification browser is open.
    /// </summary>
    public virtual void UpdateConfigUi() { }

    /// <summary>
    /// Function is called when the config ui is unloaded.
    /// </summary>
    /// <remarks>
    /// Use this to set any NodeBuilder built nodes to null so that they
    /// are populated on the next open via <see cref="BuildConfigUi"/>.
    /// </remarks>
    public virtual void UnloadConfigUi() { }

    public string ClassName => GetType().ToString().Split(".").Last();
}
