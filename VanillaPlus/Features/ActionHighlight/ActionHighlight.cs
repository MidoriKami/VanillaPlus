using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Data.ListItemNodes;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;
using Lumina.Excel.Sheets;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using Action = Lumina.Excel.Sheets.Action;

namespace VanillaPlus.Features.ActionHighlight;

public class ActionHighlight : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ActionHighlight_DisplayName,
        Description = Strings.ActionHighlight_Description,
        Type = ModificationType.UserInterface,
        Authors = ["attickdoor", "Zeffuro"],
        CompatibilityModule = new PluginCompatibilityModule("AbilityAnts"),
        ImageName = "ActionHighlight.png",
        IsExperimental = true,
    };

    private Hook<ActionManager.Delegates.IsActionHighlighted>? onAntsHook;

    private AntsConfig? Config { get; set; }

    private ClassJob? selectedClassJob;

    private CenteredIconNode? backgroundImageNode;
    private TextNode? selectOptionTextNode;
    private TabbedContentNode? actionTabsNode;
    private ListNode<Action, ActionConfigListItem>? jobActionListNode;
    private ListNode<Action, ActionConfigListItem>? roleActionListNode;

    public override async Task OnEnableAsync() {
        Config = await AntsConfig.Load();

        unsafe {
            onAntsHook = IGameInteropProvider.Get().HookFromAddress<ActionManager.Delegates.IsActionHighlighted>(
                ActionManager.MemberFunctionPointers.IsActionHighlighted,
                OnActionHighlighted
            );
        }

        await onAntsHook.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await onAntsHook.DisposeAsync();
        onAntsHook = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .TabbedContent(tabBuilder => tabBuilder
            .AddTab("Job Configurations", BuildOptionsTab)
            .AddTab("General Settings", BuildGeneralOptionsTab));

    public override void UnloadConfigUi() {
        selectedClassJob = null;
        backgroundImageNode = null;
        selectOptionTextNode = null;
        actionTabsNode = null;
        jobActionListNode = null;
        roleActionListNode = null;
    }

    private void BuildOptionsTab(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .RatioSplit([0.3f, 0.7f],
            configure: ratioConfigure => {
                ratioConfigure.LayoutFill = LayoutFill.Both;
            },
            leftSplit => leftSplit
                .List<ClassJob, ClassJobListItemNode>([
                    .. IDataManager.Get().GetExcelSheet<ClassJob>()
                        .Where(classJob => !classJob.Abbreviation.IsEmpty)
                        .OrderBy(classJob => classJob.UIPriority),
                ], OnClassJobSelected),
            rightSplit => rightSplit
                .FittedContent(firstPage => firstPage
                    .AddNode(backgroundImageNode = new CenteredIconNode {
                        IsVisible = false,
                        Alpha = 0.075f,
                    })
                    .TextWarningFilled("Select an option on the left.", out selectOptionTextNode)
                    .TabbedContent(tabBuilder => tabBuilder
                        .AddTab("Job Actions", BuildJobActionsTab)
                        .AddTab("Role Actions", BuildRoleActionsTab)
                    , out actionTabsNode, configure => configure.IsVisible = false
                )));

    private void BuildJobActionsTab(NodeBuilder builder) => builder
        .Spacer(5.0f)
        .List(selectedClassJob is null ? [] : GetClassActions(selectedClassJob.Value), out jobActionListNode,
            configure => {
                configure.NodeReferenceData = (selectedClassJob, Config);
                configure.ItemSpacing = 4.0f;
            });

    private void BuildRoleActionsTab(NodeBuilder builder) => builder
        .Spacer(5.0f)
        .List(selectedClassJob is null ? [] :  [
            .. IDataManager.Get().GetExcelSheet<Action>()
                .Where(action => action.ClassJobCategory.Value.ClassesJobs[(int)selectedClassJob.Value.RowId])
                .Where(action => action is { IsRoleAction: true, IsPvP: false }),
        ], out roleActionListNode,
        configure => {
            configure.NodeReferenceData = (selectedClassJob, Config);
            configure.ItemSpacing = 4.0f;
        });

    private void BuildGeneralOptionsTab(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .TextCentered("General", 18)
        .Spacer(2.0f)
        .Separator()
        .Spacer(6.0f)
        .CheckboxRow("Only show in combat", Config?.ShowOnlyInCombat ?? false, newValue => {
            Config?.ShowOnlyInCombat = newValue;
            Config?.Save();
        })
        .CheckboxRow("Ant only on final stack", Config?.AntOnlyOnFinalStack ?? false, newValue => {
            Config?.AntOnlyOnFinalStack = newValue;
            Config?.Save();
        })
        .CheckboxRow("Only show usable actions", Config?.ShowOnlyUsableActions ?? false, newValue => {
            Config?.ShowOnlyUsableActions = newValue;
            Config?.Save();
        })
        .CheckboxRow("Use global delay time", Config?.UseGlocalPreAntMs ?? false, newValue => {
            Config?.UseGlocalPreAntMs = newValue;
            Config?.Save();
        })
        .Spacer(10.0f)
        .TextCentered("Global delay time", 18)
        .Spacer(2.0f)
        .Separator()
        .Spacer(6.0f)
        .InputInt(Config?.PreAntTimeMs ?? 3000, 0, 50000, newValue => {
            Config?.PreAntTimeMs = newValue;
            Config?.Save();
        });

    private void OnClassJobSelected(ClassJob classJob) {
        selectedClassJob = classJob;

        backgroundImageNode?.IconId = classJob.RowId + 62000;
        backgroundImageNode?.IsVisible = true;

        jobActionListNode?.NodeReferenceData = (selectedClassJob, Config);
        jobActionListNode?.Options = GetClassActions(classJob);

        roleActionListNode?.NodeReferenceData = (selectedClassJob, Config);
        roleActionListNode?.Options = [
            .. IDataManager.Get().GetExcelSheet<Action>()
                .Where(action => action.ClassJobCategory.Value.ClassesJobs[(int)classJob.RowId])
                .Where(action => action is { IsRoleAction: true, IsPvP: false }),
        ];

        selectOptionTextNode?.IsVisible = false;
        actionTabsNode?.IsVisible = true;
    }

    private unsafe bool OnActionHighlighted(ActionManager* actionManager, ActionType actionType, uint actionId) {
        if (IObjectTable.Get().LocalPlayer is not { Level: var playerLevel, GameObjectId: var playerId, ClassJob: var classJob }) return false;
        if (Config is null) return false;

        var original = onAntsHook!.Original(actionManager, actionType, actionId);
        if (original) return original;
        if (actionType is not ActionType.Action) return original;

        if (Config.ShowOnlyInCombat && !ICondition.Get().IsInCombat) return original;
        if (actionManager->GetActionStatus(actionType, actionId, playerId, false) != 0) return original;

        var action = IDataManager.Get().GetExcelSheet<Action>().GetRow(actionId);

        if (Config.ShowOnlyUsableActions && action.ClassJobLevel > playerLevel) return original;

        var classJobSettings = Config.ClassJobConfigs.FirstOrDefault(entry => entry.ClassJobId == classJob.RowId);
        if (classJobSettings is null) return original;

        var actionSettings = classJobSettings.ActionSettings.FirstOrDefault(actionSetting => actionSetting.ActionId ==  actionId);
        if (actionSettings is null) return original;

        if (!actionSettings.IsEnabled) return original;

        var thresholdMs = Config.UseGlocalPreAntMs ? Config.PreAntTimeMs : actionSettings.ThresholdMs;
        var maxCharges = ActionManager.GetMaxCharges(actionId, playerLevel);
        var recastActive = actionManager->IsRecastTimerActive(actionType, actionId);
        var recastTime = actionManager->GetRecastTime(actionType, actionId);
        var recastElapsed = actionManager->GetRecastTimeElapsed(actionType, actionId);

        if (maxCharges is 0) {
            if (!recastActive) return true;

            return recastTime - recastElapsed <= thresholdMs / 1000.0f;
        }

        var currentCharges = actionManager->GetCurrentCharges(actionId);
        var perChargeRecast = ActionManager.GetAdjustedRecastTime(ActionType.Action, actionId) / 1000.0f;

        if (!Config.AntOnlyOnFinalStack) {
            if (currentCharges > 0 && !recastActive) return true;

            var nextChargeBoundary = (currentCharges + 1) * perChargeRecast;
            var timeLeft = nextChargeBoundary - recastElapsed;

            return timeLeft <= thresholdMs / 1000.0f;
        }
        else {
            if (currentCharges >= maxCharges) return true;
            if (currentCharges < maxCharges - 1) return false;

            var finalChargeBoundary = maxCharges * perChargeRecast;
            var timeLeft = finalChargeBoundary - recastElapsed;

            return timeLeft <= thresholdMs / 1000.0f;
        }
    }

    /// <summary>
    /// Gets all valid actions for the specified ClassJob.
    /// </summary>
    public static List<Action> GetClassActions(ClassJob classJob) => [
        .. IDataManager.Get().GetExcelSheet<Action>()
            .Where(action => IsValidAction(action, classJob))
            .DistinctBy(action => action.RowId),
    ];

    /// <summary>
    /// Returns true for actions that belong to the specified ClassJob <b>or its parent class</b>.
    /// </summary>
    private static bool IsPlayerClassAction(Action action, ClassJob classJob)
        => action.IsPlayerAction && action.ClassJobCategory.Value.IncludesJob(classJob);

    /// <summary>
    /// Returns true for actions that can be used, but only as flip actions from other skills, such as dancer steps.
    /// </summary>
    private static bool IsUnassignableClassAction(Action action, ClassJob classJob)
        => action is { IsPlayerAction: false, ClassJob.RowId: 0, ClassJobLevel: not 0 }
           && action.IsUsableByJob(classJob);

    /// <summary>
    /// Returns true for actions that we want to allow ActionHighlight to highlight.
    /// </summary>
    internal static bool IsValidAction(Action action, ClassJob classJob)
        => action is { IsPvP: false, IsRoleAction: false, RowId: not (2272u or 29581u or 1584u) } // Rabbit Medium and 六道輪廻 (should be a PVP action) and Purify
           && (action.ActionCategory.RowId == 4 || action.Recast100ms > 150)
           && (IsPlayerClassAction(action, classJob) || IsUnassignableClassAction(action, classJob));

    /// <summary>
    /// Returns true for actions that are valid for the specified ClassJob.
    /// </summary>
    internal static bool IsValidRoleAction(Action action, ClassJob classJob)
        => action is { IsPvP: false, IsRoleAction: true }
           && action.ClassJobCategory.Value.IncludesJob(classJob);
}
