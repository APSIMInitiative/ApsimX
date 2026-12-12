using Models.CLEM.Activities;
using Models.CLEM.Interfaces;
using Models.Core;
using System.IO;
using System.Linq;

namespace Models.CLEM.DescriptiveSummary.Core;

/// <summary>
/// Represents descriptive summary for CLEM Events component.
/// </summary>
public class CLEMEventsSummary : DescriptiveSummaryProviderBase<CLEMEvents>
{
    /// <inheritdoc/>
    public override void BuildSummary()
    {
        if(ModelTyped.Clock is null)
        {
            if (ModelTyped.Parent is Clock _clock)
            {
                ModelTyped.Clock = _clock;
            }
            else
                return;
        }

        if (!FormatForParentControl)
            generator.AddBlockWithText($"The simulation is performed from {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.Clock.StartDate.ToShortDateString())} to {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.Clock.EndDate.ToShortDateString())}");

        string output = $"CLEM is running using a {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.TimeStep)} time step";
        if (ModelTyped.TimeStep == TimeStepTypes.Custom)
        {
            output += $" of {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.CustomTimeStep)} days";
        }
        generator.AddBlockWithText(output);

        if (ModelTyped.Structure.FindAll<RuminantActivityGrazeAll>().Any() || ModelTyped.Structure.FindAll<RuminantActivityGrazePasture>().Any() || ModelTyped.Structure.FindAll<RuminantActivityGrazePastureHerd>().Any())
        {
            generator.AddBlockWithText($"Ecological indicators will be calculated every {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.EcologicalIndicatorsCalculationInterval)} months starting at the end of {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.EcologicalIndicatorsCalculationMonth)}");
        }
    }
}
