using Models.CLEM.Activities;
using Models.CLEM.Groupings;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models.CLEM.DescriptiveSummary.Groupings;

/// <summary>
/// Represents a descriptive summary provider for the monthly ruminant feed group filter.
/// </summary>
public class RuminantFeedGroupMonthlySummary : GroupSummaryBase<RuminantFeedGroupMonthly>
{
    //
    //
    // COPIED FROM RUMINANT FEED GROUP SUMMARY and modified for Monthly amount reporting
    //
    //

    /// <summary>
    /// Initialises a new instance of the <see cref="RuminantFeedGroupMonthlySummary"/> class.
    /// </summary>
    public RuminantFeedGroupMonthlySummary()
    {
        SummaryStyle = HTMLSummaryStyle.SubActivity;
    }

    ///<inheritdoc/>
    public override List<ChildComponentGroup> GetChildrenInSummary()
    {
        var model = ModelTyped;
        if (model is null) return [];

        return
        [
            new ChildComponentGroup(
                id: "default",
                model: CLEMModel,
                childType: typeof(Filter),
                missing: ""
                )
        ];
    }

    /// <inheritdoc/>
    public override void BuildSummary()
    {
        using StringWriter htmlWriter = new();
        if (ModelTyped.Parent.GetType() != typeof(RuminantActivityFeed))
        {
            generator.AddBlockWithText("This Ruminant Feed Group must be placed beneath a Ruminant Activity Feed component", "infoBanner warning");
            return;
        }

        RuminantActivityFeed feedActivity = (ModelTyped.Parent as RuminantActivityFeed);
        RuminantFeedActivityTypes ft = feedActivity.FeedStyle;

        string starter = "";
        switch (ft)
        {
            case RuminantFeedActivityTypes.SpecifiedDailyAmount:
            case RuminantFeedActivityTypes.SpecifiedDailyAmountPerIndividual:
                htmlWriter.Write($"{DescriptiveSummaryGenerator.DisplaySummaryValueSnippet("Monthly amount")} specified");
                break;
            case RuminantFeedActivityTypes.ProportionOfFeedAvailable:
            case RuminantFeedActivityTypes.ProportionOfWeight:
            case RuminantFeedActivityTypes.ProportionOfPotentialIntake:
            case RuminantFeedActivityTypes.ProportionOfRemainingIntakeRequired:
                htmlWriter.Write($"{DescriptiveSummaryGenerator.DisplaySummaryValueSnippet("Monthly proportion")} specified ");
                break;
            default:
                break;
        }

        bool overfeed = false;
        string feedstyle = "";
        switch (ft)
        {
            case RuminantFeedActivityTypes.ProportionOfFeedAvailable:
                feedstyle = "of the available food supply";
                overfeed = true;
                break;
            case RuminantFeedActivityTypes.SpecifiedDailyAmountPerIndividual:
                feedstyle = "per individual per day";
                overfeed = true;
                break;
            case RuminantFeedActivityTypes.SpecifiedDailyAmount:
                overfeed = true;
                feedstyle = "per day";
                break;
            case RuminantFeedActivityTypes.ProportionOfWeight:
                overfeed = true;
                feedstyle = "live weight";
                break;
            case RuminantFeedActivityTypes.ProportionOfPotentialIntake:
                feedstyle = "potential intake";
                break;
            case RuminantFeedActivityTypes.ProportionOfRemainingIntakeRequired:
                feedstyle = "remaining intake";
                break;
            default:
                break;
        }
        htmlWriter.Write($"{starter} {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(feedstyle)} ");

        string forceFedString = "fed";
        if (feedActivity.ForceFeed && feedActivity.ForceIntakeAllowed())
        {
            forceFedString = "force-fed";
        }

        switch (ft)
        {
            case RuminantFeedActivityTypes.ProportionOfFeedAvailable:
                htmlWriter.Write("will be fed to all individuals that match the following conditions:");
                break;
            case RuminantFeedActivityTypes.SpecifiedDailyAmount:
                htmlWriter.Write($"combined is {forceFedString} to all individuals that match the following conditions:");
                break;
            case RuminantFeedActivityTypes.SpecifiedDailyAmountPerIndividual:
                htmlWriter.Write($"is {forceFedString} to each individual that matches the following conditions:");
                break;
            default:
                htmlWriter.Write($"is {forceFedString} to the individuals that match the following conditions:");
                break;
        }

        generator.AddBlockWithText(htmlWriter.ToString());

        if (overfeed)
        {
            string overfedText = "Individual's intake will be limited to Potential intake x the modifier for max overfeeding";
            if (!(ModelTyped.Parent as RuminantActivityFeed).StopFeedingWhenSatisfied)
            {
                overfedText += ", with excess food still utilised but wasted";
            }
            generator.AddBlockWithText(overfedText);

        }

        if (ft == RuminantFeedActivityTypes.SpecifiedDailyAmount)
        {
            generator.AddBlockWithText("Note: This is a specified daily amount fed to the entire herd. If insufficient provided, each individual's potential intake will not be met", "infoBanner warning");
        }
    }

}

