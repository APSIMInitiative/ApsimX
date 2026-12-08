using Models.CLEM.Groupings;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models.CLEM.DescriptiveSummary.Groupings;

/// <summary>
/// Represents descriptive summary provider for the Fodder limits filter group.
/// </summary>
public class FodderLimitsFilterGroupSummary : GroupSummaryBase<FodderLimitsFilterGroup>
{
    /// <summary>
    /// Initialises a new instance of the <see cref="FodderLimitsFilterGroupSummary"/> class with the specified parameters.
    /// </summary>
    public FodderLimitsFilterGroupSummary()
    {
        SummaryStyle = HTMLSummaryStyle.Filter;
    }

    /// <inheritdoc/>
    public override void BuildSummary()
    {
        generator.AddBlockWithText("The following ruminants will have a set monthly proportion of intake that can come from each pasture age pool");
    }
}
