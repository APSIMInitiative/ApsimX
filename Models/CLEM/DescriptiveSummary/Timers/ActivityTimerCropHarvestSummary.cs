using DocumentFormat.OpenXml.Wordprocessing;
using Models.CLEM.Timers;
using System;
using System.IO;

namespace Models.CLEM.DescriptiveSummary.Timers;

/// <summary>
/// Represents descriptive summary for ActivityTimerCropHarvest component.
/// </summary>
public class ActivityTimerCropHarvestSummary : TimerSummaryBase<ActivityTimerCropHarvest>
{
    /// <inheritdoc/>
    public override void BuildSummary()
    {
        using StringWriter htmlWriter = new();
        if (ModelTyped.OffsetMonthHarvestStart + ModelTyped.OffsetMonthHarvestStop == 0)
        {
            htmlWriter.Write("At harvest");
        }
        else if (ModelTyped.OffsetMonthHarvestStop == 0 && ModelTyped.OffsetMonthHarvestStart < 0)
        {
            htmlWriter.Write($"All {GetMonthsSnippet("start")} before harvest (\"first\" if using HarvestType)");
        }
        else if (ModelTyped.OffsetMonthHarvestStop > 0 && ModelTyped.OffsetMonthHarvestStart == 0)
        {
            htmlWriter.Write($"All {GetMonthsSnippet("stop")} after harvest (\"last\" if using HarvestType)");
        }
        else if (ModelTyped.OffsetMonthHarvestStop == ModelTyped.OffsetMonthHarvestStart)
        {
            htmlWriter.Write($"Perform {GetMonthsSnippet("stop")} {((ModelTyped.OffsetMonthHarvestStop < 0) ? "before \"first\" (if using HarvestType)" : "after \"last\" (if using HarvestType)")} harvest");
        }
        else
        {
            htmlWriter.Write($"Start {GetMonthsSnippet("start")} ");
            htmlWriter.Write((ModelTyped.OffsetMonthHarvestStart > 0) ? "after \"last\" (if using HarvestType) " : "before \"first\" (if using HarvestType) ");
            htmlWriter.Write($" harvest and stop {GetMonthsSnippet("stop")} ");
            htmlWriter.Write((ModelTyped.OffsetMonthHarvestStop > 0) ? "after \"last\" (if using HarvestType)" : "before \"first\" (if using HarvestType)");
        }
        generator.AddBlockWithText(htmlWriter.ToString(), "entryValue filterItem");
    }

    /// <summary>Provides the <c>GetMonthsSnippet</c> operation.</summary>
    /// <param name="startorstop">The startorstop.</param>
    /// <returns>The resulting value.</returns>
    private string GetMonthsSnippet(string startorstop)
    {
        if (startorstop.Equals("start", StringComparison.OrdinalIgnoreCase))
        {
            return $"{DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(Math.Abs(ModelTyped.OffsetMonthHarvestStart))} {DescriptiveSummaryGenerator.DisplayPlural(Math.Abs(ModelTyped.OffsetMonthHarvestStart), "month")}";
        }
        return $"{DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(Math.Abs(ModelTyped.OffsetMonthHarvestStop))} {DescriptiveSummaryGenerator.DisplayPlural(Math.Abs(ModelTyped.OffsetMonthHarvestStop), "month")}";
    }

}
