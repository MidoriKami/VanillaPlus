using System.Numerics;
using System;
using System.Threading.Tasks;
using Dalamud.Game.Command;
using Dalamud.Plugin.Services;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI.Nodes;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using VanillaPlus.Features.RecentlyLootedWindow.Addons;
using VanillaPlus.Native.Addons;

namespace VanillaPlus.Features.RecentlyLootedWindow;

public class RecentlyLootedWindow : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_RecentlyLootedWindow,
        Description = Strings.ModificationDescription_RecentlyLootedWindow,
        ImageName = "RecentlyLootedWindow.png",
        Type = ModificationType.NewWindow,
        Authors = ["MidoriKami"],
    };

    private RecentlyLootedListAddon? addonRecentlyLooted;
    private KeybindListener? keybindListener;
    private AddonConfig? recentlyLootedAddonSettings;
    private TextNode? keybindTextNode;

    private static readonly Vector2 DefaultWindowSize = new(250.0f, 350.0f);

    public override async Task OnEnableAsync() {
        recentlyLootedAddonSettings = await AddonConfig.Load("RecentlyLooted.addon.json");

        addonRecentlyLooted = new RecentlyLootedListAddon {
            Size = recentlyLootedAddonSettings.GetWindowSizeWithDefault(DefaultWindowSize),
            InternalName = "RecentlyLooted",
            Title = Strings.RecentlyLootedWindow_Title,
        };

        keybindListener = new KeybindListener {
            Callback = OnKeybindPressed,
            Keybind = recentlyLootedAddonSettings.Keybind,
            IsEnabled = recentlyLootedAddonSettings.KeybindEnabled,
            DisableInCombat = recentlyLootedAddonSettings.DisableInCombat,
        };

        ICommandManager.Get().AddHandler("/recentloot", new CommandInfo(OnFateListCommand) {
            HelpMessage = Strings.NodeList_OpenCommandHelp.Format(Strings.RecentlyLootedWindow_Title),
        });
        IFramework.Get().Update += OnFrameworkUpdate;
    }

    public override async Task OnDisableAsync() {
        IFramework.Get().Update -= OnFrameworkUpdate;
        ICommandManager.Get().RemoveHandler("/recentloot");

        await addonRecentlyLooted.DisposeAsyncSafe();
        addonRecentlyLooted = null;

        keybindListener = null;
        recentlyLootedAddonSettings = null;
        keybindTextNode = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) {
        var windowSize = recentlyLootedAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize) ?? DefaultWindowSize;

        nodeBuilder
            .Spacer(10.0f)
            .VerticalList(listBuilder => listBuilder
                .TextCentered(Strings.Settings, 18)
                .Spacer(2.0f)
                .Separator()
                .Spacer(6.0f)
                .CheckboxRow(Strings.AddonConfig_KeybindLabel, recentlyLootedAddonSettings?.KeybindEnabled ?? true, newValue => {
                    recentlyLootedAddonSettings?.KeybindEnabled = newValue;
                    keybindListener?.IsEnabled = newValue;
                    recentlyLootedAddonSettings?.Save();
                })
                .Spacer(4.0f)
                .RatioSplit([0.5f, 0.5f], configure: configureSplit => configureSplit.ShowSeparators = false,
                    leftSplit => leftSplit.Text(recentlyLootedAddonSettings?.Keybind.ToString() ?? string.Empty, out keybindTextNode, textNode => textNode.FontSize = 14),
                    rightSplit => rightSplit.TextButton(Strings.AddonConfig_ChangeKeybind, async void () => {
                        try {
                            if (recentlyLootedAddonSettings is null) return;

                            var newKeybind = await KeybindConfigAddon.ShowAsync(recentlyLootedAddonSettings.Keybind, CancellationToken);
                            if (newKeybind is null) return;

                            recentlyLootedAddonSettings.Keybind = newKeybind;
                            await IFramework.Get().Run(() => {
                                keybindListener?.Keybind = newKeybind;
                                keybindTextNode?.String = newKeybind.ToString();
                            });
                            await recentlyLootedAddonSettings.Save();
                        }
                        catch (Exception exception) {
                            IPluginLog.Get().Error(exception, "Failed to update Recently Looted keybind.");
                        }
                    }))
                .Spacer(10.0f)
                .TextCentered(Strings.AddonConfig_WindowSizeLabel, 16)
                .Separator()
                .Spacer(6.0f)
                .InputIntRow(Strings.AddonConfig_WindowWidthLabel, (int)windowSize.X, 1, ushort.MaxValue, newValue => {
                    var currentSize = recentlyLootedAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize);
                    recentlyLootedAddonSettings?.WindowSize = new Vector2(newValue, currentSize?.Y ?? DefaultWindowSize.Y);
                    _ = recentlyLootedAddonSettings?.Save();
                })
                .InputIntRow(Strings.AddonConfig_WindowHeightLabel, (int)windowSize.Y, 1, ushort.MaxValue, newValue => {
                    var currentSize = recentlyLootedAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize);
                    recentlyLootedAddonSettings?.WindowSize = new Vector2(currentSize?.X ?? DefaultWindowSize.X, newValue);
                    recentlyLootedAddonSettings?.Save();
                })
                .Spacer(2.0f)
                .TextCentered(Strings.AddonConfig_ReloadHint)
                .Spacer(10.0f)
                .TextCentered(Strings.AddonConfig_AdditionalOptions, 16)
                .Separator()
                .Spacer(6.0f)
                .CheckboxRow(Strings.AddonConfig_DisableKeybindInCombat, recentlyLootedAddonSettings?.DisableInCombat ?? true, newValue => {
                    recentlyLootedAddonSettings?.DisableInCombat = newValue;
                    keybindListener?.DisableInCombat = newValue;
                    recentlyLootedAddonSettings?.Save();
                }));
    }

    public override void UnloadConfigUi()
        => keybindTextNode = null;

    private void OnFrameworkUpdate(IFramework framework)
        => keybindListener?.Update();

    private void OnFateListCommand(string command, string arguments)
        => addonRecentlyLooted?.Toggle();

    private void OnKeybindPressed(ref bool isHandled) {
        IFramework.Get().Run(() => addonRecentlyLooted?.Toggle());

        isHandled = true;
    }
}
