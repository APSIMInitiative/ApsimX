using Models.CLEM.Groupings;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models.CLEM.DescriptiveSummary.Groupings;

/// <summary>
/// Represents a descriptive summary provider for the labour group filter.
/// </summary>
public class LabourGroupSummary : GroupSummaryBase<LabourGroup>
{
    /// <summary>
    /// Initialises a new instance of the <see cref="LabourGroupSummary"/> class.
    /// </summary>
    public LabourGroupSummary()
    {
        SummaryStyle = HTMLSummaryStyle.Filter;
    }

    /// <inheritdoc/>
    public override void BuildSummary()
    {
    }
}
