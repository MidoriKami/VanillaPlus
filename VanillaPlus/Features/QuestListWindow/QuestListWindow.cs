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

namespace VanillaPlus.Features.QuestListWindow;

public class QuestListWindow : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_QuestListWindow,
        Description = Strings.ModificationDescription_QuestListWindow,
        ImageName = "QuestList.png",
        Type = ModificationType.NewWindow,
        Authors = ["MidoriKami"],
    };

    private QuestListAddon? questListAddon;
    private KeybindListener? keybindListener;
    private AddonConfig? questListAddonSettings;
    private TextNode? keybindTextNode;

    private static readonly Vector2 DefaultWindowSize = new(300.0f, 400.0f);

    public override async Task OnEnableAsync() {
        questListAddonSettings = await AddonConfig.Load("QuestList.addon.json");

        questListAddon = new QuestListAddon {
            Size = questListAddonSettings.GetWindowSizeWithDefault(DefaultWindowSize),
            InternalName = "QuestList",
            Title = Strings.QuestListWindow_Title,
        };

        keybindListener = new KeybindListener {
            Callback = OnKeybindPressed,
            Keybind = questListAddonSettings.Keybind,
            IsEnabled = questListAddonSettings.KeybindEnabled,
            DisableInCombat = questListAddonSettings.DisableInCombat,
        };

        ICommandManager.Get().AddHandler("/questlist", new CommandInfo(OnQuestListCommand) {
            HelpMessage = Strings.NodeList_OpenCommandHelp.Format(Strings.QuestListWindow_Title),
        });
        IFramework.Get().Update += OnFrameworkUpdate;
    }

    public override async Task OnDisableAsync() {
        IFramework.Get().Update -= OnFrameworkUpdate;
        ICommandManager.Get().RemoveHandler("/questlist");

        await questListAddon.DisposeAsyncSafe();
        questListAddon = null;

        keybindListener = null;
        questListAddonSettings = null;
        keybindTextNode = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) {
        var windowSize = questListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize) ?? DefaultWindowSize;

        nodeBuilder
            .Spacer(10.0f)
            .VerticalList(listBuilder => listBuilder
                .TextCentered(Strings.Common_Settings, 18)
                .Spacer(2.0f)
                .Separator()
                .Spacer(6.0f)
                .CheckboxRow(Strings.AddonConfig_KeybindLabel, questListAddonSettings?.KeybindEnabled ?? true, newValue => {
                    questListAddonSettings?.KeybindEnabled = newValue;
                    keybindListener?.IsEnabled = newValue;
                    questListAddonSettings?.Save();
                })
                .Spacer(4.0f)
                .RatioSplit([0.5f, 0.5f], configure: configureSplit => configureSplit.ShowSeparators = false,
                    leftSplit => leftSplit.Text(questListAddonSettings?.Keybind.ToString() ?? string.Empty, out keybindTextNode, textNode => textNode.FontSize = 14),
                    rightSplit => rightSplit.TextButton(Strings.AddonConfig_ChangeKeybind, async void () => {
                        try {
                            if (questListAddonSettings is null) return;

                            var newKeybind = await KeybindConfigAddon.ShowAsync(questListAddonSettings.Keybind, CancellationToken);
                            if (newKeybind is null) return;

                            questListAddonSettings.Keybind = newKeybind;
                            keybindListener?.Keybind = newKeybind;
                            keybindTextNode?.String = newKeybind.ToString();
                            await questListAddonSettings.Save();
                        }
                        catch (Exception exception) {
                            IPluginLog.Get().Error(exception, "Failed to update Quest List keybind.");
                        }
                    }))
                .Spacer(10.0f)
                .TextCentered(Strings.AddonConfig_WindowSizeLabel, 16)
                .Separator()
                .Spacer(6.0f)
                .InputIntRow(Strings.AddonConfig_WindowWidthLabel, (int)windowSize.X, 1, ushort.MaxValue, newValue => {
                    var currentSize = questListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize);
                    questListAddonSettings?.WindowSize = new Vector2(newValue, currentSize?.Y ?? DefaultWindowSize.Y);
                    questListAddon?.Size = questListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize) ?? DefaultWindowSize;
                    questListAddonSettings?.Save();
                })
                .InputIntRow(Strings.AddonConfig_WindowHeightLabel, (int)windowSize.Y, 1, ushort.MaxValue, newValue => {
                    var currentSize = questListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize);
                    questListAddonSettings?.WindowSize = new Vector2(currentSize?.X ?? DefaultWindowSize.X, newValue);
                    questListAddon?.Size = questListAddonSettings?.GetWindowSizeWithDefault(DefaultWindowSize) ?? DefaultWindowSize;
                    questListAddonSettings?.Save();
                })
                .Spacer(2.0f)
                .TextCentered(Strings.AddonConfig_ReloadHint)
                .Spacer(10.0f)
                .TextCentered(Strings.AddonConfig_AdditionalOptions, 16)
                .Separator()
                .Spacer(6.0f)
                .CheckboxRow(Strings.AddonConfig_DisableKeybindInCombat, questListAddonSettings?.DisableInCombat ?? true, newValue => {
                    questListAddonSettings?.DisableInCombat = newValue;
                    keybindListener?.DisableInCombat = newValue;
                    questListAddonSettings?.Save();
                }));
    }

    public override void UnloadConfigUi()
        => keybindTextNode = null;

    private void OnFrameworkUpdate(IFramework framework)
        => keybindListener?.Update();

    private void OnQuestListCommand(string command, string arguments)
        => questListAddon?.Toggle();

    private void OnKeybindPressed(ref bool isHandled) {
        IFramework.Get().Run(() => questListAddon?.Toggle());

        isHandled = true;
    }
}
