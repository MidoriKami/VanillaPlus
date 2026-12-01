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
    /// Indicates this modification is experimental in nature and may cause issues.
    /// </summary>
    public virtual bool IsExperimental => false;

    /// <summary>
    /// Warning message to display similar to IsExperimental.
    /// </summary>
    public virtual string? WarningMessage => null;

    /// <summary>
    /// Set this to the filename of an image in the Assets folder, the image must be square or it will render very weirdly.
    /// </summary>
    public virtual string? ImageName => null;

    public string Name => LongName.Split(".").Last();
    private string LongName => GetType().ToString();
}
