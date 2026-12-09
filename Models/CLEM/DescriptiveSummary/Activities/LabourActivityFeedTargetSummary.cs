using Models.CLEM.Activities;
using Models.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Models.CLEM.DescriptiveSummary.Activities;

/// <summary>
/// Represents descriptive summary provider for Labour Activity Feed.
/// </summary>
public class LabourActivityFeedTargetsSummary : DescriptiveSummaryProviderBase<LabourActivityFeedTarget>
{
    /// <summary>
    /// Initialises a new instance of the <see cref="LabourActivityFeedTargetsSummary"/> class with the specified parameters.
    /// </summary>
    public LabourActivityFeedTargetsSummary()
    {
        SummaryStyle = HTMLSummaryStyle.SubActivity;
    }

    /// <inheritdoc/>
    public override void BuildSummary()
    {
        using StringWriter htmlWriter = new();
        htmlWriter.Write(DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.Metric, "Metric not set"));
        htmlWriter.Write($"{DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.TargetValue)} units per AE per day");
        htmlWriter.Write($" up to a maximum of {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.TargetMaximumValue, errorNotSet: true)}");
        generator.AddBlockWithText(htmlWriter.ToString());

        if (ModelTyped.OtherSourcesValue > 0)
        {
            generator.AddBlockWithText($"{DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.TargetMaximumValue, errorNotSet: true)} is provided from sources outside the human food store");
        }
    }
}
