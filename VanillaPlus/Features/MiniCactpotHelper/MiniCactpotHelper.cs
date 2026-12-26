using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Services.Controllers;
using KamiToolKit.Core.Enums;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using Exception = System.Exception;
using OperationCanceledException = System.OperationCanceledException;
using KamiToolKit.UI.Nodes.Components;

namespace VanillaPlus.Features.MiniCactpotHelper;

public class MiniCactpotHelper : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_MiniCactpotHelper,
        Description = Strings.ModificationDescription_MiniCactpotHelper,
        ImageName = "MiniCactpotHelper.png",
        Authors = ["MidoriKami"],
        Type = ModificationType.UserInterface,
        CompatibilityModule = new PluginCompatibilityModule("MiniCactpotSolver"),
    };

    private AddonController<AddonLotteryDaily>? lotteryDailyController;

    private MiniCactpotHelperConfig? config;
    private PerfectCactpot? perfectCactpot;

    private int[]? boardState;
    private GameGrid? gameGrid;
    private Task? gameTask;
    private ButtonBase? configButton;

    public override async Task OnEnableAsync() {
        config = await MiniCactpotHelperConfig.Load();

        perfectCactpot = new PerfectCactpot();
        boardState = [];

        unsafe {
            lotteryDailyController = new AddonController<AddonLotteryDaily> {
                AddonName = "LotteryDaily",
                OnPostSetup = SetupLotteryDaily,
                OnPostUpdate = UpdateLotteryDaily,
                OnFinalize = FinalizeLotteryDaily,
            };
        }

        await lotteryDailyController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        gameTask?.Dispose();
        gameTask = null;

        await lotteryDailyController.DisposeAsyncSafe();
        lotteryDailyController = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.ConfigCategory_Animations, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .CheckboxRow(Strings.ConfigLabel_EnableAnimations, config?.EnableAnimations ?? true, newValue => {
                config?.EnableAnimations = newValue;
                config?.Save();
                gameGrid?.UpdateButtonStyle(config);
            })
            .Spacer(10.0f)
            .TextCentered(Strings.Common_Icon, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .IconMultiSelect(Strings.Common_Icon, config?.IconId ?? 61332, newValue => {
                config?.IconId = newValue;
                config?.Save();
                gameGrid?.UpdateButtonStyle(config);
            }, 61332, 90452, 234008)
            .Spacer(10.0f)
            .TextCentered(Strings.ConfigCategory_Colors, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .ColorEditRow(Strings.ConfigLabel_ButtonColor, config?.ButtonColor ?? KnownColor.White.Vector() with { W = 0.8f }, KnownColor.White.Vector() with { W = 0.8f }, newValue => {
                config?.ButtonColor = newValue;
                config?.Save();
                gameGrid?.UpdateButtonStyle(config);
            })
            .ColorEditRow(Strings.ConfigLabel_LaneColor, config?.LaneColor ?? KnownColor.White.Vector(), KnownColor.White, newValue => {
                config?.LaneColor = newValue;
                config?.Save();
                gameGrid?.UpdateButtonStyle(config);
            }));

    private unsafe void SetupLotteryDaily(AddonLotteryDaily* addon) {
        if (config is null) return;
        if (addon is null) return;

        var buttonContainerNode = addon->GetNodeById(8);
        if (buttonContainerNode is null) return;

        gameGrid = new GameGrid(config) {
            Size = new Vector2(542.0f, 320.0f),
        };
        gameGrid.AttachNode(buttonContainerNode);

        configButton = new CircleButtonNode {
            Position = new Vector2(8.0f, 8.0f),
            Size = new Vector2(32.0f, 32.0f),
            Icon = CircleButtonIcon.GearCog,
            TextTooltip = Strings.Tooltip_ConfigEzMiniCactpot,
            OnClick = System.ModificationBrowserAddon.Toggle,
        };
        configButton.AttachNode(buttonContainerNode);
    }

    private unsafe void UpdateLotteryDaily(AddonLotteryDaily* addon) {
        if (perfectCactpot is null) return;

        var newState = Enumerable.Range(0, 9).Select(i => addon->GameNumbers[i]).ToArray();
        if (!boardState?.SequenceEqual(newState) ?? true) {
            try {
                if (gameTask is null or { Status: TaskStatus.RanToCompletion or TaskStatus.Faulted or TaskStatus.Canceled }) {
                    gameTask = Task.Run(() => {

                        if (!newState.Contains(0)) {
                            gameGrid?.SetActiveButtons(null);
                            gameGrid?.SetActiveLanes(null);
                        }
                        else {
                            var solution = perfectCactpot.Solve(newState);
                            var activeIndexes = solution
                                .Select((value, index) => new { value, index })
                                .Where(item => item.value)
                                .Select(item => item.index)
                                .ToArray();

                            if (solution.Length is 8) {
                                gameGrid?.SetActiveButtons(null);
                                gameGrid?.SetActiveLanes(activeIndexes);
                            }
                            else {
                                gameGrid?.SetActiveButtons(activeIndexes);
                                gameGrid?.SetActiveLanes(null);
                            }
                        }
                    });
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) {
                IPluginLog.Get().Exception(ex);
            }
        }

        boardState = newState;
    }

    private unsafe void FinalizeLotteryDaily(AddonLotteryDaily* addon) {
        gameGrid?.Dispose();
        gameGrid = null;

        configButton?.Dispose();
        configButton = null;
    }
}
