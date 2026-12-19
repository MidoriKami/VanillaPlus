using System.ComponentModel;

namespace VanillaPlus.Enums;

public enum ModificationType {

    /// <summary>
    /// Not intended for actual use, only used to prevent loading SampleGameModification
    /// </summary>
    Hidden,

    /// <summary>
    /// Not intended for actual use
    /// </summary>
    [Description(nameof(Strings.ModificationType_Debug))]
    Debug,

    /// <summary>
    /// Adds a new native window to the game
    /// </summary>
    [Description(nameof(Strings.ModificationType_NewWindow))]
    NewWindow,

    /// <summary>
    /// Modifies some aspect of the base games user interface
    /// </summary>
    [Description(nameof(Strings.ModificationType_UserInterface))]
    UserInterface,

    /// <summary>
    /// Modifies some type of base game functionality to make it behave differently
    /// </summary>
    [Description(nameof(Strings.ModificationType_GameBehavior))]
    GameBehavior,

    /// <summary>
    /// Adds inventory-related features to the game
    /// </summary>
    [Description(nameof(Strings.ModificationType_Inventory))]
    Inventory,

    /// <summary>
    /// Adds map-related features to the game
    /// </summary>
    [Description(nameof(Strings.ModificationType_Map))]
    Map,

    /// <summary>
    /// Adds a new native overlay to the game
    /// </summary>
    [Description(nameof(Strings.ModificationType_NewOverlay))]
    NewOverlay,

    /// <summary>
    /// Seasonal modules that may be available only for a limited time
    /// </summary>
    [Description(nameof(Strings.ModificationType_Seasonal))]
    Seasonal,
}
