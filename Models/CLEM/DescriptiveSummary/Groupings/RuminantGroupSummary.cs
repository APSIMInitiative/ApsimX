using Models.CLEM.Groupings;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models.CLEM.DescriptiveSummary.Groupings;

/// <summary>
/// Represents descriptive summary provider for the Ruminant Group filter.
/// </summary>
public class RuminantGroupSummary : GroupSummaryBase<RuminantGroup>
{
    /// <summary>
    /// Initialises a new instance of the <see cref="RuminantGroupSummary"/> class.
    /// </summary>
    public RuminantGroupSummary()
    {
        SummaryStyle = HTMLSummaryStyle.Filter;
    }

    /// <inheritdoc/>
    public override void BuildSummary()
    {
    }
}
