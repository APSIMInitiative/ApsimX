using Docker.DotNet.Models;
using Models.CLEM.Activities;
using System;
using System.Linq;

namespace Models.CLEM.DescriptiveSummary.Activities;

/// <summary>
/// Represents descriptive summary provider for Finance Activity Income.
/// </summary>
public class FinanceActivityIncomeSummary : DescriptiveSummaryProviderBase<FinanceActivityIncome>
{
    /// <inheritdoc/>
    public override void BuildSummary()
    {
        generator.AddBlockWithText($"Earn {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.Amount, warnZero: true)} paid into {DescriptiveSummaryGenerator.DisplaySummaryResourceTypeSnippet(ModelTyped.AccountName)}");
    }
}
