using Models.CLEM.Extras;
using Models.CLEM.Activities;
using Models.CLEM.Groupings;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Models.CLEM.Reporting
{
    /// <summary>
    /// Provides reporting for each individual ruminant to data store.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [Description("Provides individual ruminant details for reporting. This uses the current timing rules and herd filters applied to its branch of the user interface tree. It also requires a suitable report object to be present.")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Reporting/RuminantHerdReport.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class ReportRuminantHerd : CLEMModel, IValidatableObject
    {
        /// <summary>Link to the DataStore.</summary>
        [Link(IsOptional = true)]
        private readonly ResourcesHolder resources = null;

        /// <summary>The Ruminant Herd component.</summary>
        private RuminantHerd ruminantHerd;

        /// <summary>
        /// Gets or sets a value specifying whether to report at initialisation.
        /// </summary>
        [Description("Report at start of simulation")]
        public bool ReportAtStart { get; set; } = true;

        /// <summary>
        /// Gets or sets a value specifying a value to specify when the report will be generated within time step events.
        /// </summary>
        [Description("Within time step reporting style")]
        public WithinTimeStepTimingStyle WithinTimeStepTiming { get; set; } = WithinTimeStepTimingStyle.Normal;

        /// <summary>
        /// Report item was generated event handler.
        /// </summary>
        public event EventHandler OnReportItemGenerated;

        /// <summary>
        /// Gets or sets the the details of the summary group for reporting.
        /// </summary>
        [JsonIgnore]
        public RuminantReportItemEventArgs ReportDetails { get; set; }

        /// <summary>
        /// Reports an item that is generated and ready for reporting.
        /// </summary>
        /// <param name="e">The report item event data.</param>
        protected virtual void ReportItemGenerated(RuminantReportItemEventArgs e)
        {
            OnReportItemGenerated?.Invoke(this, e);
        }

        /// <summary>An event handler responding to <c>CLEMHerdSummary</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMHerdSummary")]
        private void OnCLEMLate(object sender, EventArgs e)
        {
            if (WithinTimeStepTiming == WithinTimeStepTimingStyle.Late && TimingOK)
            {
                ReportHerd();
            }
        }

        /// <summary>An event handler responding to <c>CLEMAnimalMark</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMAnimalMark")]
        private void OnCLEMNormal(object sender, EventArgs e)
        {
            if (WithinTimeStepTiming == WithinTimeStepTimingStyle.Normal && TimingOK)
            {
                ReportHerd();
            }
        }

        /// <summary>An event handler responding to <c>CLEMDoCutAndCarry</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMDoCutAndCarry")]
        private void OnCLEMEarly(object sender, EventArgs e)
        {
            if (WithinTimeStepTiming == WithinTimeStepTimingStyle.Early && TimingOK)
            {
                ReportHerd();
            }
        }

        #region validation
        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            ruminantHerd = resources.FindResourceGroup<RuminantHerd>();
            // check that this activity has a parent of type CropActivityManageProduct
            if (ruminantHerd is null)
            {
                yield return new ValidationResult($"No ruminant herd resource could be found for [ReportRuminantHerd] [{this.Name}]", ["Missing resource"]);
            }
            if (!Structure.FindChildren<RuminantGroup>().Any())
            {
                yield return new ValidationResult($"The [ReportRuminantHerd] [{this.Name}] requires at least one filter group to identify individuals to report", ["Missing ruminant filter group"]);
            }
        }

        #endregion

        /// <summary>An event handler responding to <c>CLEMValidate</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMValidate")]
        private void OnCLEMValidate(object sender, EventArgs e)
        {
            if (ReportAtStart)
            {
                ReportHerd();
            }
        }

        /// <summary>Reports all selected individuals.</summary>
        private void ReportHerd()
        {
            // warning if the same individual is in multiple filter groups it will be entered more than once

            ReportDetails = new RuminantReportItemEventArgs();
            // get all filter groups below.
            foreach (var fgroup in Structure.FindChildren<RuminantGroup>())
            {
                foreach (Ruminant item in fgroup.Filter(ruminantHerd?.Herd))
                {
                    ReportDetails.RumObj = item; // as RuminantFemale;
                    ReportItemGenerated(ReportDetails);
                }
            }
        }
    }

    /// <summary>
    /// Represents and report item for an individual ruminant.
    /// </summary>
    [Serializable]
    public class RuminantReportItemEventArgs : EventArgs
    {
        /// <summary>
        /// Gets or sets the individual ruminant to report.
        /// </summary>
        public object RumObj { get; set; }

        /// <summary>
        /// Gets the individual <c href="Ruminant"/> to report.
        /// </summary>
        public Ruminant Individual { get { return RumObj as Ruminant; } }

        /// <summary>
        /// Gets the individual <c href="Ruminant"/> to report as <c href="RuminantFemale"/>.
        /// </summary>
        public RuminantFemale Female { get { return RumObj as RuminantFemale; } }

        /// <summary>
        /// Gets the individual <c href="Ruminant"/> to report as <c href="RuminantMale"/>.
        /// </summary>
        public RuminantMale Male { get { return RumObj as RuminantMale; } }

        /// <summary>
        /// Gets or sets the category string.
        /// </summary>
        public string Category { get; set; }
    }
}


