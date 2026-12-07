using Models.CLEM.Activities;
using Models.CLEM.Groupings;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Models.CLEM.Reporting
{
    /// <summary>
    /// Provides summarised reporting of the other animals to the data store.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("This component will generate an event for each cohort pr the animal types.")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Reporting/OtherAnimalsSummary.htm")]
    public class SummariseOtherAnimals : CLEMModel
    {
        /// <summary>Cached value used for resources.</summary>
        [Link]
        private readonly ResourcesHolder resources = null;
        /// <summary>Current time step value.</summary>
        private int timestep = 0;
        /// <summary>Cached value used for other animals.</summary>
        private OtherAnimals otherAnimals;

        /// <summary>
        /// Report item was generated event handler.
        /// </summary>
        public event EventHandler OnReportItemGenerated;

        /// <summary>
        /// Gets or sets the details of the summary group for reporting.
        /// </summary>
        [JsonIgnore]
        public HerdReportItemGeneratedEventArgs ReportDetails { get; set; }

        /// <summary>List of filters that define the herd.</summary>
        [JsonIgnore]
        private List<OtherAnimalsGroup> cohortFilters;

        /// <summary>
        /// Provides report item generated and ready for reporting.
        /// </summary>
        /// <param name="e">The <see cref="HerdReportItemGeneratedEventArgs"/> instance containing the event data.</param>
        protected virtual void ReportItemGenerated(HerdReportItemGeneratedEventArgs e)
        {
            OnReportItemGenerated?.Invoke(this, e);
        }

        /// <summary>An event handler responding to <c>Commencing</c> for handling the event.</summary>
        /// <param name="sender">Event sender.</param>
        /// <param name="e">Event arguments.</param>
        [EventSubscribe("Commencing")]
        private void OnCommencing(object sender, EventArgs e)
        {
            otherAnimals = resources.FindResourceGroup<OtherAnimals>();

            // determine any herd filtering
            cohortFilters = [];
            IModel current = this;
            while (current.GetType() != typeof(ZoneCLEM))
            {
                var filterGroup = current.Children.OfType<OtherAnimalsGroup>();
                if (filterGroup.Count() > 1)
                {
                    Summary.WriteMessage(this, "Multiple other animal filter groups have been supplied for [" + current.Name + "]" + Environment.NewLine + "Only the first filter group will be used.", MessageType.Warning);
                }
                if (filterGroup.FirstOrDefault() != null)
                {
                    cohortFilters.Insert(0, filterGroup.FirstOrDefault());
                }
                current = current.Parent as IModel;
            }

            // get full name for reporting
            current = this;
            string name = this.Name;
            while (current.GetType() != typeof(ZoneCLEM))
            {
                string quoteName = (current.GetType() == typeof(ActivitiesHolder)) ? "[" + current.Name + "]" : current.Name;
                name = quoteName + "." + name;
                current = current.Parent as IModel;
            }
        }

        /// <summary>An event handler responding to <c>CLEMHerdSummary</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMHerdSummary")]
        private void OnCLEMHerdSummary(object sender, EventArgs e)
        {
            timestep++;
            if (!this.TimingOK) return;

            // get all cohorts
            IEnumerable<OtherAnimalsTypeCohort> cohortsToReport = otherAnimals.GetCohorts(cohortFilters, true);

            // weaned
            foreach (var oaCohort in  cohortsToReport.OrderBy(a => a.Sex).ThenBy(a => a.AgeDetails.InDays))
            {
                ReportDetails = new HerdReportItemGeneratedEventArgs()
                {
                    Group = oaCohort.ID.ToString(),
                    Age = oaCohort.AgeDetails.InDays,
                    AgeInYears = oaCohort.AgeDetails.InDays / 12.0,
                    Sex = oaCohort.Sex.ToString(),
                    Number = oaCohort.Number,
                    AverageWeight = oaCohort.Weight,
                    Breed = oaCohort.AnimalType.Name,
                    TimeStep = timestep
                };
                ReportItemGenerated(ReportDetails);
            }
        }
    }
}
