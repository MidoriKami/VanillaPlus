using System.ComponentModel;

namespace VanillaPlus.Features.ClockOverlay;

public enum ClockType {
    [Description(nameof(Strings.ClockOverlay_LocalTime))]
    Local,

    [Description(nameof(Strings.ClockOverlay_ServerTime))]
    Server,

    [Description(nameof(Strings.ClockOverlay_EorzeaTime))]
    Eorzea,
}
