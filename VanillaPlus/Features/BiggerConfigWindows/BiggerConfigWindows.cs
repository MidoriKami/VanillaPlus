using System.Threading.Tasks;
using KamiToolKit.Controls.Builders;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.BiggerConfigWindows;

public class BiggerConfigWindows : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.BiggerConfigWindows_DisplayName,
        Description = Strings.BiggerConfigWindows_Description,
        ImageName = "BiggerConfigWindows.png",
        Type = ModificationType.UserInterface,
        Authors = ["MidoriKami"],
    };

    private SystemConfigController? systemConfigController;
    private CharacterConfigController? characterConfigController;

    private BiggerConfigWindowsConfig? config;

    public override async Task OnEnableAsync() {
        config = await BiggerConfigWindowsConfig.Load();

        systemConfigController = new SystemConfigController {
            Config = config,
        };

        await systemConfigController.EnableAsync();

        characterConfigController = new CharacterConfigController {
            Config = config,
        };

        await characterConfigController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await characterConfigController.DisposeAsyncSafe();
        characterConfigController = null;

        await systemConfigController.DisposeAsyncSafe();
        systemConfigController = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.BiggerConfigWindows_CategoryGeneral, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .Row(Strings.BiggerConfigWindows_SystemConfigAdditionalSize, inputBuilder => inputBuilder
                .InputInt((int)(config?.SystemConfigAdditionalHeight ?? 350.0f), 0, 4000, newValue => {
                    config?.SystemConfigAdditionalHeight = newValue;
                    config?.Save();
                }, input => input.Step = 5))
            .Row(Strings.BiggerConfigWindows_CharacterConfigAdditionalSize, inputBuilder => inputBuilder
                .InputInt((int)(config?.CharacterConfigAdditionalHeight ?? 350.0f), 0, 4000, newValue => {
                    config?.CharacterConfigAdditionalHeight = newValue;
                    config?.Save();
                }, input => input.Step = 5)));
}
