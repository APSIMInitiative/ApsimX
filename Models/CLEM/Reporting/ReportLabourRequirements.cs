using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using System;

namespace Models.CLEM.Reporting
{
    /// <summary>
    /// Provides reporting of labour requirements to a formatted HTML file.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.CLEMView")]
    [PresenterName("UserInterface.Presenters.LabourAllocationPresenter")]
    [ValidParent(ParentType = typeof(CLEMFolder))]
    [ValidParent(ParentType = typeof(ZoneCLEM))]
    [Description("This report presents a summary of labour required for all activities.")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Reporting/LabourRequirements.htm")]
    public class ReportLabourRequirements : Model, ISpecificOutputFilename
    {
        /// <summary>
        /// Gets the name of filename to save labour report.
        /// </summary>
        public string HtmlOutputFilename { get { return "LabourAllocationSummary.html"; } }
    }
}
