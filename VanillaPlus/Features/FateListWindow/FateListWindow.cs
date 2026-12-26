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

namespace VanillaPlus.Features.FateListWindow;

public class FateListWindow : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_FateListWindow,
        Description = Strings.ModificationDescription_FateListWindow,
        ImageName = "FateListWindow.png",
        Type = ModificationType.NewWindow,
        Authors = ["MidoriKami"],
    };

    private FateListAddon? addonFateList;
    private KeybindListener? keybindListener;
    private AddonConfig? fateListAddonSettings;
    private TextNode? keybindTextNode;

    private static readonly Vector2 DefaultWindowSize = new(300.0f, 400.0f);

    public override async Task OnEnableAsync() {
        fateListAddonSettings = await AddonConfig.Load("FateList.addon.json");

        addonFateList = new FateListAddon {
            Size = fateListAddonSettings.GetWindowSizeWithDefault(DefaultWindowSize),
            InternalName = "FateList",
            Title = Strings.FateListWindow_Title,
        };

        keybindListener = new KeybindListener {
            Callback = OnKeybindPressed,
            Keybind = fateListAddonSettings.Keybind,
            IsEnabled = fateListAddonSettings.KeybindEnabled,
            DisableInCombat = fateListAddonSettings.DisableInCombat,
        };

        ICommandManager.Get().AddHandler("/fatelist", new CommandInfo(OnFateListCommand) {
            HelpMessage = Strings.NodeList_OpenCommandHelp.Format(Strings.FateListWindow_Title),
        });
        IFramework.Get().Update += OnFrameworkUpdate;
    }

    public override async Task OnDisableAsync() {
        IFramework.Get().Update -= OnFrameworkUpdate;
        ICommandManager.Get().RemoveHandler("/fatelist");

        await addonFateList.DisposeAsyncSafe();
        addonFateList = null;

        keybindListener = null;
        fateListAddonSettings = null;
        keybindTextNode = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) {
        var windowSize = fateListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize) ?? DefaultWindowSize;

        nodeBuilder
            .Spacer(10.0f)
            .VerticalList(listBuilder => listBuilder
                .TextCentered(Strings.Common_Settings, 18)
                .Spacer(2.0f)
                .Separator()
                .Spacer(6.0f)
                .CheckboxRow(Strings.AddonConfig_KeybindLabel, fateListAddonSettings?.KeybindEnabled ?? true, newValue => {
                    fateListAddonSettings?.KeybindEnabled = newValue;
                    keybindListener?.IsEnabled = newValue;
                    fateListAddonSettings?.Save();
                })
                .Spacer(4.0f)
                .RatioSplit([0.5f, 0.5f], configure: configureSplit => configureSplit.ShowSeparators = false,
                    leftSplit => leftSplit.Text(fateListAddonSettings?.Keybind.ToString() ?? string.Empty, out keybindTextNode, textNode => textNode.FontSize = 14),
                    rightSplit => rightSplit.TextButton(Strings.AddonConfig_ChangeKeybind, async void () => {
                        try {
                            if (fateListAddonSettings is null) return;

                            var newKeybind = await KeybindConfigAddon.ShowAsync(fateListAddonSettings.Keybind, CancellationToken);
                            if (newKeybind is null) return;

                            fateListAddonSettings.Keybind = newKeybind;
                            keybindListener?.Keybind = newKeybind;
                            keybindTextNode?.String = newKeybind.ToString();
                            await fateListAddonSettings.Save();
                        }
                        catch (Exception exception) {
                            IPluginLog.Get().Error(exception, "Failed to update Fate List keybind.");
                        }
                    }))
                .Spacer(10.0f)
                .TextCentered(Strings.AddonConfig_WindowSizeLabel, 16)
                .Separator()
                .Spacer(6.0f)
                .InputIntRow(Strings.AddonConfig_WindowWidthLabel, (int)windowSize.X, 1, ushort.MaxValue, newValue => {
                    var currentSize = fateListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize);
                    fateListAddonSettings?.WindowSize = new Vector2(newValue, currentSize?.Y ?? DefaultWindowSize.Y);
                    addonFateList?.Size = fateListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize) ?? DefaultWindowSize;
                    fateListAddonSettings?.Save();
                })
                .InputIntRow(Strings.AddonConfig_WindowHeightLabel, (int)windowSize.Y, 1, ushort.MaxValue, newValue => {
                    var currentSize = fateListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize);
                    fateListAddonSettings?.WindowSize = new Vector2(currentSize?.X ?? DefaultWindowSize.X, newValue);
                    addonFateList?.Size = fateListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize) ?? DefaultWindowSize;
                    fateListAddonSettings?.Save();
                })
                .Spacer(2.0f)
                .TextCentered(Strings.AddonConfig_ReloadHint)
                .Spacer(10.0f)
                .TextCentered(Strings.AddonConfig_AdditionalOptions, 16)
                .Separator()
                .Spacer(6.0f)
                .CheckboxRow(Strings.AddonConfig_DisableKeybindInCombat, fateListAddonSettings?.DisableInCombat ?? true, newValue => {
                    fateListAddonSettings?.DisableInCombat = newValue;
                    keybindListener?.DisableInCombat = newValue;
                    fateListAddonSettings?.Save();
                }));
    }

    public override void UnloadConfigUi()
        => keybindTextNode = null;

    private void OnFrameworkUpdate(IFramework framework)
        => keybindListener?.Update();

    private void OnFateListCommand(string command, string arguments)
        => addonFateList?.Toggle();

    private void OnKeybindPressed(ref bool isHandled) {
        IFramework.Get().Run(() => addonFateList?.Toggle());

        isHandled = true;
    }
}
