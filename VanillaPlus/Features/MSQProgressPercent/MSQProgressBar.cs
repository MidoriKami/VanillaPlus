using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Services.Controllers;
using KamiToolKit.Core.Enums;
using Lumina.Excel.Sheets;
using Lumina.Extensions;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using KamiToolKit.UI.Nodes.Components;

namespace VanillaPlus.Features.MSQProgressPercent;

public class MSQProgressBar : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.MSQProgressBar_DisplayName,
        Description = Strings.MSQProgressBar_Description,
        ImageName = "MSQProgressBar.png",
        Type = ModificationType.UserInterface,
        Authors = ["MidoriKami"],
    };

    private AddonController? scenarioTreeAddonController;
    private ProgressBarNode? progressBarNode;

    private Dictionary<ExVersion, Range>? expansionRanges;
    private MSQProgressBarConfig? config;

    public override async Task OnEnableAsync() {
        config = await MSQProgressBarConfig.Load();

        expansionRanges = [];

        foreach (var expansion in IDataManager.Get().GetExcelSheet<ExVersion>()) {
            var scenarioTreesForExpansion = IDataManager.Get().GetExcelSheet<ScenarioTree>()
                .Where(scenarioTree => IDataManager.Get().GetExcelSheet<Quest>().GetRowOrDefault(scenarioTree.RowId)?.Expansion.RowId == expansion.RowId)
                .ToList();

            var min = scenarioTreesForExpansion.Min(entry => entry.Unknown2);
            var max = scenarioTreesForExpansion.Max(entry => entry.Unknown2);

            expansionRanges.TryAdd(expansion, min..max);

            IPluginLog.Get().Debug($"Range for {expansion.Name}: {min}..{max}", "MSQProgressBar");
        }

        unsafe {
            scenarioTreeAddonController = new AddonController {
                AddonName = "ScenarioTree",
                OnSetup = ScenarioTreeSetup,
                OnUpdate = ScenarioTreeUpdate,
                OnFinalize = ScenarioTreeFinalize,
            };
        }

        await scenarioTreeAddonController.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await scenarioTreeAddonController.DisposeAsyncSafe();
        scenarioTreeAddonController = null;

        expansionRanges?.Clear();
        expansionRanges = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered(Strings.MSQProgressBar_CategoryGeneral, 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .ComboRow(Strings.MSQProgressBar_LabelMode, [MSQProgressBarMode.EntireGame, MSQProgressBarMode.Expansion], config?.Mode ?? MSQProgressBarMode.Expansion, newValue => {
                config?.Mode = newValue;
                config?.Save();
            }, value => value switch {
                MSQProgressBarMode.EntireGame => Strings.MSQProgressBar_ModeEntireGame,
                MSQProgressBarMode.Expansion => Strings.MSQProgressBar_ModeExpansion,
                _ => string.Empty,
            })
            .ColorEditRow(Strings.MSQProgressBar_LabelBarColor, config?.BarColor ?? KnownColor.White.Vector(), KnownColor.White, newValue => {
                config?.BarColor = newValue;
                config?.Save();
            }));

    private unsafe void ScenarioTreeSetup(AtkUnitBase* addon) {
        var targetPositioningNode = addon->GetNodeById<AtkComponentNode>(13);
        var msqTextNode = targetPositioningNode->SearchNodeById<AtkTextNode>(6);

        progressBarNode = new ProgressBarNode {
            Size = new Vector2(msqTextNode->Width, 9.0f),
            Position = new Vector2(0.0f, msqTextNode->Height - 3.0f),
            TextTooltip = string.Format(Strings.MSQProgressBar_TooltipCurrentProgress, "000"),
            Progress = 0.5f,
        };
        progressBarNode.AttachNode(msqTextNode, NodePosition.BeforeTarget);
    }

    private unsafe void ScenarioTreeUpdate(AtkUnitBase* addon) {
        if (expansionRanges is null) return;
        if (config is null) return;
        if (addon->AtkValuesCount < 7) return;

        if (addon->AtkValuesSpan[6].Type is not AtkValueType.String) {
            progressBarNode?.Progress = 1.0f;

            progressBarNode?.TextTooltip = config.Mode switch {
                MSQProgressBarMode.EntireGame => Strings.MSQProgressBar_TooltipGameComplete,
                MSQProgressBarMode.Expansion => "Expansion Complete! Good job.",
                _ => "Error Parsing GameMode.",
            };

            return;
        }

        var currentQuest = int.Parse(addon->AtkValuesSpan[6].String.ToString());
        var expansionRange = expansionRanges.FirstOrNull(pair => pair.Value.Contains(currentQuest));
        if (expansionRange is not { Value: var range }) return;

        switch (config.Mode) {
            case MSQProgressBarMode.EntireGame:
                var minTreeEntry = expansionRanges.Values.Min(expansion => expansion.Start.Value);
                var maxTreeEntry = expansionRanges.Values.Max(expansion => expansion.End.Value);
                var length = maxTreeEntry - minTreeEntry;

                progressBarNode?.Progress = (float)(currentQuest - minTreeEntry) / length;
                progressBarNode?.TextTooltip = string.Format(Strings.MSQProgressBar_TooltipGameProgress, progressBarNode.Progress * 100.0f);
                break;

            case MSQProgressBarMode.Expansion:
                progressBarNode?.Progress = (float)(currentQuest - range.Start.Value) / range.Length;
                progressBarNode?.TextTooltip = string.Format(Strings.MSQProgressBar_TooltipExpansionProgress, progressBarNode.Progress * 100.0f);
                break;
        }

        progressBarNode?.BarColor = config.BarColor with { W = 1.0f };
        progressBarNode?.Alpha = config.BarColor.W;
    }

    private unsafe void ScenarioTreeFinalize(AtkUnitBase* _) {
        progressBarNode?.Dispose();
        progressBarNode = null;
    }
}
