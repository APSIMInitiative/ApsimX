using DocumentFormat.OpenXml.Drawing.Charts;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using System.IO;

namespace Models.CLEM.DescriptiveSummary.Resources;

/// <summary>
/// Represents descriptive summary provider for LandType (sub-resource).
/// </summary>
public class LandTypeSummary : DescriptiveSummaryProviderBase<LandType>
{
    /// <inheritdoc/>
    public override void BuildSummary()
    {
        var model = ModelTyped;
        if (model is null) return;

        if (model.LandArea == 0)
        {
            Generator.AddBlockWithText("No area has been set for this land type", "infoBanner error");
        }
        else
        {
            if (model.ProportionOfTotalArea == 0)
                Generator.AddBlockWithText($"The proportion of total area assigned to this land type is {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(model.ProportionOfTotalArea, warnZero: true)} so no area is assigned.", "infoBanner error");
            else
            {
                string units = "";
                if (string.IsNullOrWhiteSpace(model.Units) == false)
                {
                    units = $" {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(model.Units)}";
                }
                string propBuildings = "";
                if (model.PortionBuildings > 0)
                    propBuildings = $", {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(model.PortionBuildings*model.UsableArea)} of which is occupied by buildings";
                string usable = "";
                if (model.UsableArea != model.LandArea)
                    usable = $" of which {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(model.UsableArea)} is usable";


                Generator.AddBlockWithText($"This land type has an {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(model.LandArea, warnZero: true)}{units}{usable}{propBuildings}");
            }
        }
        Generator.AddBlockWithText($"This land type is identified as {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(model.SoilType)}");
    }
}
