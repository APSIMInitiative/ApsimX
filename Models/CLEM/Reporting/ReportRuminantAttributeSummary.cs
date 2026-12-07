using Models.CLEM.Activities;
using Models.CLEM.Groupings;
using Models.CLEM.Interfaces;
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
    /// Represents an activity that summarises attribute value statistics for groups of individuals.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.ReportView")]
    [PresenterName("UserInterface.Presenters.CLEMReportResultsPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [Description("This Report will generate statistics relating to an Attribute value from a specified tag")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Reporting/RuminantAttributeSummary.htm")]
    public class ReportRuminantAttributeSummary : CLEMModel, ICLEMUI, IValidatableObject
    {
        /// <summary>Represents the <c>resources</c> value.</summary>
        [Link(IsOptional = true)]
        private readonly ResourcesHolder resources = null;
        
        /// <summary>Cached value used for ruminant herd.</summary>
        private RuminantHerd ruminantHerd;

        /// <summary>
        /// Gets or sets the attribute tag to filter by.
        /// </summary>
        [Description("Attribute tag")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Attribute tag must be provided")]
        public string AttributeTag { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether to report at initialisation.
        /// </summary>
        [Description("Report at start of simulation")]
        [System.ComponentModel.DefaultValue(true)]
        public bool ReportAtStart { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether to report mate values for breeders.
        /// </summary>
        [Description("Report values for last mate")]
        public bool ReportMateValues { get; set; } = true;

        /// <summary>
        /// Gets or sets the number of months since mating to report last mate.
        /// </summary>
        [Description("Maximum months since mating to report last mate")]
        public int MaxMonthsToReportMate { get; set; } = 12;

        /// <summary>
        /// Report item was generated event handler.
        /// </summary>
        public event EventHandler OnReportItemGenerated;

        /// <summary>
        /// Gets or sets the the last attribute statistics reported.
        /// </summary>
        [JsonIgnore]
        public RuminantAttributeStatisticsEventArgs LastStatistics { get; set; }

        /// <summary>
        /// Reports an item that is generated and ready for reporting.
        /// </summary>
        /// <param name="e">The report item event data.</param>
        protected virtual void ReportItemGenerated(RuminantAttributeStatisticsEventArgs e)
        {
            OnReportItemGenerated?.Invoke(this, e);
        }

        /// <summary>An event handler responding to <c>SubscribeToEvents</c> for handling the event.</summary>
        /// <param name="sender">Sender object..</param>
        /// <param name="args">Event data.</param>
        [EventSubscribe("SubscribeToEvents")]
        private void OnConnectToEvents(object sender, EventArgs args)
        {
            Report report = Structure.FindChild<Report>();
            if (report is null)
            {
                report = new Report();
                Structure.AddChild(report);
            }
            report.Name = Name;
            report.VariableNames = [
                "[Clock].Today as Date",
                $"[{Name}].LastStatistics.GroupName as Group",
                $"[{Name}].LastStatistics.Statistics.Count as CountAttr",
                $"[{Name}].LastStatistics.Statistics.Total as Individuals",
                $"[{Name}].LastStatistics.Statistics.Average as Average",
                $"[{Name}].LastStatistics.Statistics.StandardDeviation as SD",
                $"[{Name}].LastStatistics.Statistics.TotalMate as MatedIndividuals",
                $"[{Name}].LastStatistics.Statistics.AverageMate as MateAverage",
                $"[{Name}].LastStatistics.Statistics.StandardDeviationMate as MateSD"
            ];
            report.EventNames = [$"[{Name}].OnReportItemGenerated"];
            if (!ReportMateValues)
            {
                report.VariableNames = [.. report.VariableNames.Take(6)];
            }
        }

        /// <summary>An event handler responding to <c>Commencing</c> for handling the event.</summary>
        /// <param name="sender">Event sender.</param>
        /// <param name="e">Event arguments.</param>
        [EventSubscribe("Commencing")]
        private void OnCommencing(object sender, EventArgs e)
        {
            ruminantHerd = resources.FindResourceGroup<RuminantHerd>();
            if (ruminantHerd is null) return;
        }

        /// <summary>An event handler responding to <c>CLEMHerdSummary</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMHerdSummary")]
        private void OnCLEMHerdSummary(object sender, EventArgs e)
        {
            if (TimingOK)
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
                string[] memberNames = ["Missing resource"];
                yield return new ValidationResult($"No ruminant herd resource could be found for [ReportRuminantAttributeSummary] [{this.Name}]", memberNames);
            }
            if (!Structure.FindChildren<RuminantGroup>().Any())
            {
                string[] memberNames = ["Missing ruminant filter group"];
                yield return new ValidationResult($"The [ReportRuminantAttributeSummary] [{Name}] requires at least one filter group to identify individuals to report", memberNames);
            }
            if (!Structure.FindChildren<Report>().Where(a => a.Name == this.Name).Any())
            {
                string[] memberNames = ["Missing report"];
                yield return new ValidationResult($"The [ReportRuminantAttributeSummary] [{Name}] requires an [APSIM.Report] as a child named [{Name}] to process output. Add a new report below this activity.", memberNames);
            }
        }

        #endregion

        /// <summary>An event handler responding to <c>CLEMValidate</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMValidate")]
        private void OncCLEMValidate(object sender, EventArgs e)
        {
            if (ReportAtStart)
            {
                ReportHerd();
            }
        }

        /// <summary>Reports the attribute values for individuals.</summary>
        private void ReportHerd()
        {
            // warning if the same individual is in multiple filter groups it will be considered more than once
            foreach (var fgroup in Structure.FindChildren<RuminantGroup>())
            {
                ListStatistics listStatistics = SummariseAttribute(AttributeTag, true, fgroup);
                if (listStatistics != null)
                {
                    LastStatistics = new RuminantAttributeStatisticsEventArgs()
                    {
                        GroupName = fgroup.Name,
                        Statistics = listStatistics
                    };
                    ReportItemGenerated(LastStatistics);
                }
            }
        }

        /// <summary>
        /// Provides the mean and standard deviation of an attribute value.
        /// </summary>
        /// <param name="tag">The attribute tag to summarise.</param>
        /// <param name="ignoreNotFound">A value specifying whether individuals missing the attribute should be ignored.</param>
        /// <param name="herdGroup">The optional herd filter group to apply.</param>
        /// <returns>The calculated statistics for the selected individuals.</returns>
        public ListStatistics SummariseAttribute(string tag, bool ignoreNotFound, RuminantGroup herdGroup = null)
        {
            ListStatistics listStatistics = new();
            if (ruminantHerd is null)
            {
                return listStatistics;
            }

            IEnumerable<Ruminant> herd = null;
            if (herdGroup != null)
            {
                herd = herdGroup.Filter(ruminantHerd.Herd);
            }
            else
            {
                herd = ruminantHerd.Herd;
            }

            // do not report mate if greater than max months since conception
            // if not valid report NAN that is filtered out in calculations below
            var values = herd.Where(a => !ignoreNotFound | a.Attributes.GetValue(tag) != null).Select(a => new Tuple<float, float>(
                (a.Attributes.GetValue(tag)?.StoredValue is null) ? Single.NaN : Convert.ToSingle(a.Attributes.GetValue(tag)?.StoredValue),
                (a.Sex == Sex.Female && a.DaysSince(RuminantTimeSpanTypes.Conceived, 0.0) <= MaxMonthsToReportMate) ? Single.NaN : (a.Attributes.GetValue(tag)?.StoredMateValue is null) ? Single.NaN : Convert.ToSingle(a.Attributes.GetValue(tag)?.StoredMateValue))
                ).ToList();
            if (values.Count == 0)
            {
                return listStatistics;
            }

            double sd = 0;
            Single mean = 0;
            Single sum = 0;
            var valuesPresent = values.Where(a => !float.IsNaN(a.Item1));
            if (valuesPresent.Any())
            {
                mean = valuesPresent.Average(a => a.Item1);
                sum = valuesPresent.Sum(d => Convert.ToSingle(Math.Pow(d.Item1 - mean, 2)));
                sd = Math.Sqrt((sum) / valuesPresent.Count() - 1);
                listStatistics.Average = mean;
                listStatistics.StandardDeviation = sd;
                listStatistics.Total = valuesPresent.Count();
            }

            valuesPresent = values.Where(a => !float.IsNaN(a.Item2));
            if (valuesPresent.Any())
            {
                mean = valuesPresent.Average(a => a.Item2);
                sum = valuesPresent.Sum(d => Convert.ToSingle(Math.Pow(d.Item2 - mean, 2)));
                sd = (sum == 0) ? 0 : Math.Sqrt((sum) / valuesPresent.Count() - 1);
                listStatistics.AverageMate = mean;
                listStatistics.StandardDeviationMate = sd;
                listStatistics.TotalMate = valuesPresent.Count();
            }
            listStatistics.Count = values.Count;

            return listStatistics;
        }
    }

    /// <summary>
    /// Represents ruminant attribute statistics event data for reporting.
    /// </summary>
    [Serializable]
    public class RuminantAttributeStatisticsEventArgs : EventArgs
    {
        /// <summary>
        /// Gets or sets the name of filter group.
        /// </summary>
        public string GroupName { get; set; }
        /// <summary>
        /// Gets or sets the the Attribute statistics from the group of individuals.
        /// </summary>
        public ListStatistics Statistics { get; set; }
    }

}


