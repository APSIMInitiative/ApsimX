using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Models.CLEM.DescriptiveSummary.Resources;

/// <summary>
/// Represents descriptive summary provider for SpecifyRuminant.
/// </summary>
public class SpecifyRuminantSummary : DescriptiveSummaryProviderBase<SpecifyRuminant>
{
    /// <summary>
    /// Initialises a new instance of the <see cref="SpecifyRuminantSummary"/> class.
    /// </summary>
    public SpecifyRuminantSummary()
    {
        SummaryStyle = HTMLSummaryStyle.SubResource;
    }

    ///<inheritdoc/>
    public override List<ChildComponentGroup> GetChildrenInSummary()
    {
        var model = ModelTyped;
        if (model is null) return [];

        return
        [
            new ChildComponentGroup(
                id: "cohort",
                model: CLEMModel,
                childType: typeof(RuminantTypeCohort),
                missing: "default"
                )
        ];
    }

    /// <inheritdoc/>
    public override void BuildSummary()
    {
        var model = ModelTyped;
        if (model is null) return;

        string extra = "";
        bool cohortFound = model.Structure?.FindChildren<RuminantTypeCohort>(relativeTo: model).Any() ?? false;

        if (cohortFound)
        {
            extra = " with the following details.";
        }

        generator.AddBlockWithText($"{DescriptiveSummaryGenerator.DisplaySummaryValueSnippet<double>(model.Proportion, warnZero: true)} of the individuals will be {DescriptiveSummaryGenerator.DisplaySummaryResourceTypeSnippet(model.RuminantTypeName)} {extra}:");

        if (!cohortFound)
        {
            generator.AddBlockWithText($"No {DescriptiveSummaryGenerator.DisplaySummaryResourceTypeSnippet("RuminantCohort")} describing the individuals was provided!", styleString:"infoBanner error");
        }
    }
}
