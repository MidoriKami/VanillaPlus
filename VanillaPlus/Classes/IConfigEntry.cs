using System;
using KamiToolKit.Core.Primitives;

namespace VanillaPlus.Classes;

public interface IConfigEntry : IDisposable {
    NodeBase BuildNode();

    string? Tooltip { get; set; }
}
