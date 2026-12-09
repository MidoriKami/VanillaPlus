using System;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Game.Command;
using Dalamud.Plugin.Services;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI.Nodes;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using VanillaPlus.Native.Addons;

namespace VanillaPlus.Features.ListInventory;

public class ListInventory : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_ListInventory,
        Description = Strings.ModificationDescription_ListInventory,
        ImageName = "ListInventory.png",
        Type = ModificationType.NewWindow,
        Authors = ["MidoriKami"],
    };

    private InventoryListAddon? inventoryListAddon;
    private KeybindListener? keybindListener;
    private AddonConfig? inventoryListAddonSettings;
    private TextNode? keybindTextNode;

    private static readonly Vector2 DefaultWindowSize = new(500.0f, 510.0f);

    public override async Task OnEnableAsync() {
        inventoryListAddonSettings = await AddonConfig.Load("ListInventory.addon.json");

        inventoryListAddon = new InventoryListAddon {
            Size = inventoryListAddonSettings.GetWindowSizeWithDefault(DefaultWindowSize),
            InternalName = "ListInventory",
            Title = Strings.ListInventory_Title,
        };

        keybindListener = new KeybindListener {
            Callback = OnKeybindPressed,
            Keybind = inventoryListAddonSettings.Keybind,
            IsEnabled = inventoryListAddonSettings.KeybindEnabled,
            DisableInCombat = inventoryListAddonSettings.DisableInCombat,
        };

        ICommandManager.Get().AddHandler("/listinventory", new CommandInfo(OnListInventoryCommand) {
            HelpMessage = Strings.NodeList_OpenCommandHelp.Format(Strings.ListInventory_Title),
        });
        IFramework.Get().Update += OnFrameworkUpdate;
    }

    public override async Task OnDisableAsync() {
        IFramework.Get().Update -= OnFrameworkUpdate;
        ICommandManager.Get().RemoveHandler("/listinventory");

        await inventoryListAddon.DisposeAsyncSafe();
        inventoryListAddon = null;

        keybindListener = null;
        inventoryListAddonSettings = null;
        keybindTextNode = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) {
        var windowSize = inventoryListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize) ?? DefaultWindowSize;

        nodeBuilder
            .Spacer(10.0f)
            .VerticalList(listBuilder => listBuilder
                .TextCentered(Strings.Common_Settings, 18)
                .Spacer(2.0f)
                .Separator()
                .Spacer(6.0f)
                .CheckboxRow(Strings.AddonConfig_KeybindLabel, inventoryListAddonSettings?.KeybindEnabled ?? true, newValue => {
                    inventoryListAddonSettings?.KeybindEnabled = newValue;
                    keybindListener?.IsEnabled = newValue;
                    inventoryListAddonSettings?.Save();
                })
                .Spacer(4.0f)
                .RatioSplit([0.5f, 0.5f], configure: configureSplit => configureSplit.ShowSeparators = false,
                    leftSplit => leftSplit.Text(inventoryListAddonSettings?.Keybind.ToString() ?? string.Empty, out keybindTextNode, textNode => textNode.FontSize = 14),
                    rightSplit => rightSplit.TextButton(Strings.AddonConfig_ChangeKeybind, async void () => {
                        try {
                            if (inventoryListAddonSettings is null) return;

                            var newKeybind = await KeybindConfigAddon.ShowAsync(inventoryListAddonSettings.Keybind, CancellationToken);
                            if (newKeybind is null) return;

                            inventoryListAddonSettings.Keybind = newKeybind;
                            keybindListener?.Keybind = newKeybind;
                            keybindTextNode?.String = newKeybind.ToString();
                            await inventoryListAddonSettings.Save();
                        }
                        catch (Exception exception) {
                            IPluginLog.Get().Error(exception, "Failed to update List Inventory keybind.");
                        }
                    }))
                .Spacer(10.0f)
                .TextCentered(Strings.AddonConfig_WindowSizeLabel, 16)
                .Separator()
                .Spacer(6.0f)
                .InputIntRow(Strings.AddonConfig_WindowWidthLabel, (int)windowSize.X, 1, ushort.MaxValue, newValue => {
                    var currentSize = inventoryListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize);
                    inventoryListAddonSettings?.WindowSize = new Vector2(newValue, currentSize?.Y ?? DefaultWindowSize.Y);
                    inventoryListAddon?.Size = inventoryListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize) ?? DefaultWindowSize;
                    inventoryListAddonSettings?.Save();
                })
                .InputIntRow(Strings.AddonConfig_WindowHeightLabel, (int)windowSize.Y, 1, ushort.MaxValue, newValue => {
                    var currentSize = inventoryListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize);
                    inventoryListAddonSettings?.WindowSize = new Vector2(currentSize?.X ?? DefaultWindowSize.X, newValue);
                    inventoryListAddon?.Size = inventoryListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize) ?? DefaultWindowSize;
                    inventoryListAddonSettings?.Save();
                })
                .Spacer(2.0f)
                .TextCentered(Strings.AddonConfig_ReloadHint)
                .Spacer(10.0f)
                .TextCentered(Strings.AddonConfig_AdditionalOptions, 16)
                .Separator()
                .Spacer(6.0f)
                .CheckboxRow(Strings.AddonConfig_DisableKeybindInCombat, inventoryListAddonSettings?.DisableInCombat ?? true, newValue => {
                    inventoryListAddonSettings?.DisableInCombat = newValue;
                    keybindListener?.DisableInCombat = newValue;
                    inventoryListAddonSettings?.Save();
                }));
    }

    public override void UnloadConfigUi()
        => keybindTextNode = null;

    private void OnFrameworkUpdate(IFramework framework)
        => keybindListener?.Update();

    private void OnListInventoryCommand(string command, string arguments)
        => inventoryListAddon?.Toggle();

    private void OnKeybindPressed(ref bool isHandled) {
        IFramework.Get().Run(() => inventoryListAddon?.Toggle());

        isHandled = true;
    }

}
