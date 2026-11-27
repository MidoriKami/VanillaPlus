using System;
using KamiToolKit.Core.Primitives.NodeBase;

namespace VanillaPlus.Classes;

public interface IConfigEntry : IDisposable {
    NodeBase BuildNode();

    string? Tooltip { get; set; }
}
