using Models.CLEM.Activities;
using Models.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Models.CLEM.DescriptiveSummary.Activities;

/// <summary>
/// Represents descriptive summary provider for Labour Activity Feed Target Purchase.
/// </summary>
public class LabourActivityFeedTargetPurchaseSummary : DescriptiveSummaryProviderBase<LabourActivityFeedTargetPurchase>
{
    /// <summary>
    /// Initialises a new instance of the <see cref="LabourActivityFeedTargetPurchaseSummary"/> class with the specified parameters.
    /// </summary>
    public LabourActivityFeedTargetPurchaseSummary()
    {
        SummaryStyle = HTMLSummaryStyle.SubActivity;
    }

    /// <inheritdoc/>
    public override void BuildSummary()
    {
        generator.AddBlockWithText($"{DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.FoodStoreName, "Store not set", entryStyle: HTMLSummaryStyle.Resource, errorNotSet: true)}" +
            $"will be purchased to provide {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.TargetProportion, errorNotSet: true)} of remaining intake needed to meet current targets");
    }
}
