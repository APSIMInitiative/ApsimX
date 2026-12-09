using Models.CLEM.Activities;
using System.IO;

namespace Models.CLEM.DescriptiveSummary.Activities;

/// <summary>
/// Represents descriptive summary provider for Ruminant Activity Enteric CH4.
/// </summary>
public class RuminantActivityEntericCH4Summary : RuminantActivitySummaryBase<RuminantActivityEntericCH4>
{
    /// <summary>
    /// Initialises a new instance of the <see cref="RuminantActivityEntericCH4Summary"/> class with the specified parameters.
    /// </summary>
    public RuminantActivityEntericCH4Summary()
    {
        SummaryStyle = HTMLSummaryStyle.SubActivity;
    }

    /// <inheritdoc/>
    public override void BuildSummary()
    {
        generator.AddBlockWithText($"Produces enteric methane emissions using {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.EquationToUse, errorNotSet: true, errorString: "Equation not specified")}");
        generator.AddBlockWithText($"Methane emissions will be calculated from individuals' intake and grouped by {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.GroupingStyle, "Style not set")} for reporting.");
    }
}
