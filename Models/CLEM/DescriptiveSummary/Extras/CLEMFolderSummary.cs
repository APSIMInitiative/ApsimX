using Models.CLEM.Extras;
using Models.CLEM.Activities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models.CLEM.DescriptiveSummary.Extras;

/// <summary>
/// Represents descriptive summary for CLEM Folder component.
/// </summary>
public class CLEMFolderSummary : DescriptiveSummaryProviderBase<CLEMFolder>
{
    /// <inheritdoc/>
    public override void BuildSummary()
    {
        generator.Append($"<h2>{ModelTyped.Name}</h2>");
    }
}
