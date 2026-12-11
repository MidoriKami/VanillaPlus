using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Services.Controllers;
using KamiToolKit.Services.Timelines;
using Lumina.Excel.Sheets;
using VanillaPlus.Classes;
using VanillaPlus.Enums;
using KamiToolKit.UI.Nodes;

namespace VanillaPlus.Features.MissingJobStoneLockout;

public class MissingJobStoneLockout : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_MissingJobStoneLockout,
        Description = Strings.ModificationDescription_MissingJobStoneLockout,
        ImageName = "MissingJobStone.png",
        Type = ModificationType.UserInterface,
        Authors = ["MidoriKami", "KazWolfe"],
        Tags = ["Duty Finder"],
    };

    private AddonController<AddonContentsFinder>? contentsFinderController;
    private ResNode? animationContainer;
    private TextNode? warningTextNode;
    private bool suppressed;
    private int clickCount;

    public override async Task OnEnableAsync() {
        unsafe {
            contentsFinderController = new AddonController<AddonContentsFinder> {
                AddonName = "ContentsFinder",
                OnPostSetup = SetupContentsFinder,
                OnPostUpdate = UpdateContentsFinder,
                OnPostRefresh = UpdateContentsFinder,
                OnPostRequestedUpdate = UpdateContentsFinder,
                OnFinalize = FinalizeContentsFinder,
            };
        }

        await contentsFinderController.EnableAsync();

        await IFramework.Get().Run(contentsFinderController.Enable);
    }

    public override async Task OnDisableAsync() {
        await contentsFinderController.DisposeAsyncSafe();
        contentsFinderController = null;
    }

    private unsafe void SetupContentsFinder(AddonContentsFinder* addon) {
        suppressed = false;
        clickCount = 0;

        var joinButtonNode = addon->JoinButton->OwnerNode;
        var buttonCoordinate = new Vector2(joinButtonNode->X, joinButtonNode->Y);

        var newNodeSize = new Vector2(joinButtonNode->Width + 50.0f, 30.0f);

        animationContainer = new ResNode {
            Position = buttonCoordinate - new Vector2(25.0f, 30.0f),
            Size = newNodeSize,
        };
        animationContainer.AttachNode((AtkUnitBase*)addon);

        warningTextNode = new TextNode {
            Size = newNodeSize,
            Origin = newNodeSize / 2.0f,
            AlignmentType = AlignmentType.Center,
            FontSize = 14,
            String = Strings.MissingJobStone_WarningText,
            TextTooltip = Strings.MissingJobStone_Tooltip,
            ShowClickableCursor = true,
        };
        warningTextNode.AttachNode(animationContainer);

        animationContainer.AddTimeline(new TimelineBuilder()
            .BeginFrameSet(1, 30)
            .AddLabel(1, 1, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(30, 0, AtkTimelineJumpBehavior.LoopForever, 1)
            .EndFrameSet()
            .Build());

        warningTextNode.AddTimeline(new TimelineBuilder()
            .BeginFrameSet(1, 30)
            .AddFrame(1, alpha: 155)
            .AddFrame(15, alpha: 255)
            .AddFrame(30, alpha: 155)
            .EndFrameSet()
            .Build());

        animationContainer.Timeline?.PlayAnimation(1);

        warningTextNode.AddEvent(AtkEventType.MouseClick, () => {
            if (clickCount++ >= 5) {
                suppressed = true;
                animationContainer.IsVisible = false;
            }

            warningTextNode.TextTooltip = Strings.MissingJobStone_TooltipWithCountdown.Format(6 - clickCount);
            warningTextNode.ShowTooltip();
        });
    }

    private unsafe void UpdateContentsFinder(AddonContentsFinder* addon) {
        if (animationContainer is null) return;
        var showWarning = !HasJobStoneEquipped() && CouldHaveJobStoneEquipped();

        animationContainer.IsVisible = showWarning && !suppressed;
        addon->JoinButton->SetEnabledState(!showWarning || suppressed);
    }

    private unsafe void FinalizeContentsFinder(AddonContentsFinder* addon) {
        warningTextNode?.Dispose();
        warningTextNode = null;

        animationContainer?.Dispose();
        animationContainer = null;
    }

    private static unsafe bool HasJobStoneEquipped()
        => InventoryManager.Instance()->GetInventoryContainer(InventoryType.EquippedItems)->GetInventorySlot(13)->ItemId is not 0;

    private static unsafe bool CouldHaveJobStoneEquipped() {
        var currentJob = PlayerState.Instance()->CurrentClassJobId;
        var currentLevel = PlayerState.Instance()->CurrentLevel;
        if (currentJob is 0) return false;

        var job = IDataManager.Get()
            .GetExcelSheet<ClassJob>()
            .Where(classJob => classJob.ClassJobParent.RowId != classJob.RowId)
            .FirstOrDefault(classJob => classJob.ClassJobParent.RowId == currentJob);

        if (job.RowId is 0) return false;
        if (!job.UnlockQuest.IsValid) return false;
        if (job.UnlockQuest.Value.ClassJobLevel.First() > currentLevel) return false;

        return QuestManager.IsQuestComplete(job.UnlockQuest.RowId);
    }
}
