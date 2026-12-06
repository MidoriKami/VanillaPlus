using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Interface;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Services.Controllers;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using KamiToolKit.UI.Nodes.Components;

namespace VanillaPlus.Features.ConfigSearchBar;

public class SystemConfigSearchBar : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_SystemConfigSearchBar,
        Description = Strings.ModificationDescription_SystemConfigSearchBar,
        ImageName = "SystemConfigSearchBar.png",
        Type = ModificationType.UserInterface,
        Authors = ["MidoriKami"],
    };

    private AddonController? systemConfigController;
    private SearchInputNode? systemConfigInput;
    private List<TabEntry>? systemConfigTabs;

    private ConfigSearchBarConfig? config;

    public override async Task OnEnableAsync() {
        config = await ConfigSearchBarConfig.Load();

        unsafe {
            systemConfigController = new AddonController {
                AddonName = "ConfigSystem",
                OnSetup = SetupConfigSystem,
                OnFinalize = FinalizeConfigSystem,
            };
        }

        await systemConfigController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await systemConfigController.DisposeAsyncSafe();
        systemConfigController = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.SystemConfigSearchBar_CategoryGeneral, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .Row(Strings.SystemConfigSearchBar_LabelTabHighlight, colorBuilder => colorBuilder
                .ColorEdit4(config?.TabColor ?? KnownColor.LimeGreen.Vector(), KnownColor.LimeGreen.Vector(), newValue => {
                    config?.TabColor = newValue;
                    config?.Save();
                }))
            .Row(Strings.SystemConfigSearchBar_LabelTextHighlight, colorBuilder => colorBuilder
                .ColorEdit4(config?.HighlightColor ?? KnownColor.MediumVioletRed.Vector(), KnownColor.Red.Vector(), newValue => {
                    config?.HighlightColor = newValue;
                    config?.Save();
                })));

    private unsafe void SetupConfigSystem(AtkUnitBase* addon) {
        if (config is null) return;

        addon->GetTextNodeById(3)->AtkResNode.Position -= new Vector2(0.0f, 28.0f);

        systemConfigTabs = [
            new TabEntry(addon, 7, 16, config),
            new TabEntry(addon, 8, 88, config),
            new TabEntry(addon, 9, 280, config),
            new TabEntry(addon, 10, 444, config),
            new TabEntry(addon, 11, 464, config),
            new TabEntry(addon, 12, 495, config),
            new TabEntry(addon, 13, 506, config),
            new TabEntry(addon, 14, 553, config),
        ];

        var size = new Vector2(addon->Size.X / 2.0f, 28.0f);

        var headerSize = new Vector2(addon->WindowHeaderCollisionNode->Width, addon->WindowHeaderCollisionNode->Height);
        systemConfigInput = new SearchInputNode {
            Position = headerSize / 2.0f - size / 2.0f + new Vector2(25.0f, 5.0f),
            Size = size,
            OnInputReceived = searchString => {
                foreach (var entry in systemConfigTabs) {
                    entry.TryMatchString(searchString.ToString());
                }
            },
        };

        systemConfigInput.AttachNode(addon);
    }

    private unsafe void FinalizeConfigSystem(AtkUnitBase* addon) {
        addon->GetTextNodeById(3)->AtkResNode.Position += new Vector2(0.0f, 28.0f);

        foreach (var entry in systemConfigTabs ?? []) {
            entry.Dispose();
        }
        systemConfigTabs?.Clear();
        systemConfigTabs = null;

        systemConfigInput?.Dispose();
        systemConfigInput = null;
    }
}
