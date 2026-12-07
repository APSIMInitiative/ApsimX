using Models.CLEM.Extras;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Models.CLEM.Reporting
{
    /// <summary>
    /// Provides reporting of any shortfall in resources requested to the data store.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.ReportView")]
    [PresenterName("UserInterface.Presenters.CLEMReportResultsPresenter")]
    [ValidParent(ParentType = typeof(ZoneCLEM))]
    [ValidParent(ParentType = typeof(CLEMFolder))]
    [ValidParent(ParentType = typeof(Folder))]
    [Description("This report automatically generates a ledger of all shortfalls in resource requests")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Reporting/ResourceShortfalls.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class ReportResourceShortfalls : Models.Report
    {
        /// <summary>
        /// Gets or sets the the pasture shortfall as proportion of desired intake before being reported.
        /// </summary>
        [Summary]
        [Description("Pasture shortfall as proportion of desired intake before reported")]
        [Required, GreaterThanEqualValue(0), Proportion]
        public double PropPastureShortfallOfDesiredIntake { get; set; } = 0.03;

        /// <summary>An event handler responding to <c>Commencing</c> for handling the event.</summary>
        /// <param name="sender">Event sender.</param>
        /// <param name="e">Event arguments.</param>
        [EventSubscribe("Commencing")]
        private void OnCommencing(object sender, EventArgs e)
        {
            List<string> variableNames =
            [
                "[Clock].Today as Date",
                "[Activities].LastShortfallResourceRequest.ResourceTypeName as Resource",
                "[Activities].LastShortfallResourceRequest.ActivityModel.Name as Activity",
                "[Activities].LastShortfallResourceRequest.Category as Category",
                "[Activities].LastShortfallResourceRequest.Available as Available",
                "[Activities].LastShortfallResourceRequest.Required as Required",
                "[Activities].LastShortfallResourceRequest.ShortfallStatus as Status"
            ];

            EventNames = ["[Activities].ResourceShortfallOccurred"];
            VariableNames = [.. variableNames];

            SubscribeToEvents();
        }
    }
}


