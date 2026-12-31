using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace VanillaPlus.Features.PositionalHelper;

public record UsedActionData(uint ActionId, ushort SequenceId, PositionalOutcome PositionalOutcome) {
    public ReadOnlySeString ActionName
        => IDataManager.Get().GetExcelSheet<Action>().GetRow(ActionId).Name;
}
