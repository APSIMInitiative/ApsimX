using Models.CLEM.Resources;

namespace Models.CLEM.DescriptiveSummary.Resources;

/// <summary>
/// Represents descriptive summary provider for RuminantConceptionCurve.
/// </summary>
public class RuminantConceptionCurveSummary : DescriptiveSummaryProviderBase<RuminantConceptionCurve>
{
    /// <summary>
    /// Initialises a new instance of the <see cref="RuminantConceptionCurveSummary"/> class with the specified parameters.
    /// </summary>
    public RuminantConceptionCurveSummary()
    {
        SummaryStyle = HTMLSummaryStyle.SubResourceLevel2;
    }

    /// <inheritdoc/>
    public override void BuildSummary()
    {
        var model = ModelTyped;
        if (model is null) return;

        Generator.AddBlockWithText($"Conception rates are being calculated for all breeding females using the same curve.");
        Generator.AddBlockWithText($"Conception rate coefficient = {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(model.ConceptionRateCoefficent)}");
        Generator.AddBlockWithText($"Conception rate intercept = {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(model.ConceptionRateIntercept)}");
        Generator.AddBlockWithText($"Conception rate asymptote = {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(model.ConceptionRateAsymptote)}");
    }
}
