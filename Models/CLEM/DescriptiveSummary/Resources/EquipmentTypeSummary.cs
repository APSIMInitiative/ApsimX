using Models.CLEM.Resources;

namespace Models.CLEM.DescriptiveSummary.Resources;

/// <summary>
/// Represents descriptive summary provider for EquipmentType (sub-resource).
/// </summary>
public class EquipmentTypeSummary : DescriptiveSummaryProviderBase<EquipmentType>
{
    /// <inheritdoc/>
    public override void BuildSummary()
    {
        var model = ModelTyped;
        if (model is null) return;

        Generator.AddBlockWithText($"There is a starting amount of {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(model.StartingAmount)}");
    }

}
