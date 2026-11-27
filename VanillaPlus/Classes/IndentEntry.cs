using System;
using KamiToolKit.Core.Primitives.NodeBase;

namespace VanillaPlus.Classes;

public class IndentEntry : IConfigEntry {
    public string? Tooltip { get; set; }

    public NodeBase BuildNode()
        => throw new InvalidOperationException();

    public void Dispose() { }
}
