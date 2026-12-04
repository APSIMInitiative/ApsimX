using Models.CLEM.Extras;
using Models.CLEM.Activities;
using Models.CLEM.Groupings;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Models.CLEM.Reporting
{
    /// <summary>
    /// Provides summarised reporting of the ruminant herd to the data store.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("This component will generate summarised details for a herd summary report. It uses the current timing rules and herd filters applied to its branch of the user interface tree. It also requires a suitable report object to be present.")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Reporting/RuminantHerdSummary.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class SummariseRuminantHerd : CLEMModel
    {
        /// <summary>Link to the ResourceHolder.</summary>
        [Link(IsOptional = true)]
        private readonly ResourcesHolder resources = null;
        
        /// <summary>Link to the CLEMEvents component.</summary>
        [Link(IsOptional = true)]
        private readonly CLEMEvents events = null;

        /// <summary>The time step index.</summary>
        private int timestep = 0;

        /// <summary>The RuminantHerd component to use.</summary>
        private RuminantHerd ruminantHerd;

        /// <summary>
        /// Gets or sets a value specifying the grouping style used for herd summary.
        /// </summary>
        [Description("Grouping style")]
        public SummarizeRuminantHerdStyle GroupStyle { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether include location group.
        /// </summary>
        [Description("Include location in grouping")]
        public bool AddGroupByLocation { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether include total population column.
        /// </summary>
        [Description("Include total population column")]
        public bool IncludeTotalColumn { get; set; }

        /// <summary>
        /// Report item was generated event handler.
        /// </summary>
        public event EventHandler OnReportItemGenerated;

        /// <summary>
        /// Gets or sets the the details of the summary group for reporting.
        /// </summary>
        [JsonIgnore]
        public HerdReportItemGeneratedEventArgs ReportDetails { get; set; }

        /// <summary>A list of filters that define the herd.</summary>
        [JsonIgnore]
        private List<RuminantGroup> herdFilters = null;

        /// <summary>
        /// Reports an item that is generated and ready for reporting.
        /// </summary>
        /// <param name="e">The report item event data.</param>
        protected virtual void ReportItemGenerated(HerdReportItemGeneratedEventArgs e)
        {
            OnReportItemGenerated?.Invoke(this, e);
        }

        /// <summary>
        /// Gets or sets the list of filters that define the herd.
        /// </summary>
        public List<RuminantGroup> HerdFilters { get; set; }

        /// <summary>An event handler responding to <c>Commencing</c> for handling the event.</summary>
        /// <param name="sender">Event sender.</param>
        /// <param name="e">Event arguments.</param>
        [EventSubscribe("Commencing")]
        private void OnCommencing(object sender, EventArgs e)
        {
            if (resources is null) return;
            ruminantHerd = resources.FindResourceGroup<RuminantHerd>();

            // determine any herd filtering
            herdFilters = [];
            IModel current = this;
            while (current.GetType() != typeof(ZoneCLEM))
            {
                var filterGroup = current.Children.OfType<RuminantGroup>();
                if (filterGroup.Count() > 1)
                {
                    Summary.WriteMessage(this, "Multiple ruminant filter groups have been supplied for [" + current.Name + "]" + Environment.NewLine + "Only the first filter group will be used.", MessageType.Warning);
                }
                if (filterGroup.FirstOrDefault() != null)
                {
                    herdFilters.Insert(0, filterGroup.FirstOrDefault());
                }
                current = current.Parent as IModel;
            }

            // get full name for reporting
            current = this;
            string name = Name;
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

            IEnumerable<Ruminant> herd = ruminantHerd?.Herd;
            foreach (RuminantGroup group in herdFilters)
            {
                herd = group.Filter(herd);
            }

            IEnumerable<IGrouping<Tuple<string, string, string, Sex, string>, Ruminant>> groups = null;

            if (GroupStyle != SummarizeRuminantHerdStyle.Classic)
            {
                switch (GroupStyle)
                {
                    case SummarizeRuminantHerdStyle.BySexClass:
                    case SummarizeRuminantHerdStyle.ByClass:
                        groups = herd.GroupBy(a => new Tuple<string, string, string, Sex, string>(a.Breed, a.HerdName, (AddGroupByLocation) ? a.Location : "", a.Sex, a.Class)) as IEnumerable<IGrouping<Tuple<string, string, string, Sex, string>, Ruminant>>;
                        break;
                    case SummarizeRuminantHerdStyle.ByAgeYears:
                        groups = herd.GroupBy(a => new Tuple<string, string, string, Sex, string>(a.Breed, a.HerdName, (AddGroupByLocation) ? a.Location : "", a.Sex, a.AgeInWholeYears.ToString("00"))) as IEnumerable<IGrouping<Tuple<string, string, string, Sex, string>, Ruminant>>;
                        break;
                    case SummarizeRuminantHerdStyle.ByAgeMonths:
                        groups = herd.GroupBy(a => new Tuple<string, string, string, Sex, string>(a.Breed, a.HerdName, (AddGroupByLocation) ? a.Location : "", a.Sex, Math.Truncate(a.AgeInDays/30.4).ToString())) as IEnumerable<IGrouping<Tuple<string, string, string, Sex, string>, Ruminant>>;
                        break;
                    case SummarizeRuminantHerdStyle.ByAgeYearsClass:
                        groups = herd.GroupBy(a => new Tuple<string, string, string, Sex, string>(a.AgeInWholeYears.ToString("00"), a.HerdName, (AddGroupByLocation) ? a.Location : "", a.Sex, a.Class )) as IEnumerable<IGrouping<Tuple<string, string, string, Sex, string>, Ruminant>>;
                        break;
                    default:
                        break;
                }

                // decide what groups to use
                var result = groups.Select(group => new
                {
                    Group = group.Key,
                    Info = new HerdReportItemGeneratedEventArgs
                    {
                        TimeStep = timestep,
                        Breed = group.Key.Item1,
                        Herd = group.Key.Item2,
                        Sex = group.Key.Item4.ToString(),
                        Location = group.Key.Item3,
                        Group = GroupStyle switch { SummarizeRuminantHerdStyle.ByClass => $"{group.Key.Item5}",
                            SummarizeRuminantHerdStyle.ByAgeYearsClass => $"{group.Key.Item4}.{group.Key.Item5}.{group.Key.Item1}",
                            _ => $"{group.Key.Item4}.{group.Key.Item5}",
                        },
                        Number = group.Count(),
                        Age = group.Average(a => a.AgeInDays),
                        AgeInYears = group.Average(a => a.AgeInWholeYears),
                        AverageWeight = group.Average(a => a.Weight.Live),
                        AverageProportionOfHighWeight = group.Average(a => a.Weight.ProportionOfHighWeight),
                        AverageProportionOfNormalisedWeight = group.Average(a => a.Weight.RelativeCondition),
                        AverageIntake = group.Average(a => a.Intake.SolidsDaily.ActualForTimeStep(events.Interval)),
                        AverageProportionPotentialIntake = group.Average(a => a.ProportionOfPotentialIntakeObtained),
                        AverageWeightGain = group.Average(a => a.Weight.LiveChange),
                        AdultEquivalents = group.Sum(a => a.Weight.AdultEquivalent),
                        NumberPregnant = (group.Key.Item4 == Sex.Female) ? group.OfType<RuminantFemale>().Where(a => a.IsPregnant).Count() : 0,
                        NumberLactating = (group.Key.Item4 == Sex.Female) ? group.OfType<RuminantFemale>().Where(a => a.IsLactating).Count() : 0,
                        NumberOfBirths = (group.Key.Item4 == Sex.Female) ? group.OfType<RuminantFemale>().Sum(a => a.NumberOfBirthsThisTimestep) : 0,
                        AverageIntakeDMD = group.Average(a => a.Intake.DMD),
                        AverageIntakeN = group.Average(a => a.Intake.NitrogenPercent),
                        AverageBodyConditionScore = group.Average(a => a.BodyConditionScore),
                        NumberFromPreviousClass = group.Sum(a => a.ClassChanged ? 1 : 0),
                    }
                });

                foreach (var item in result)
                {
                    ReportDetails = item.Info;
                    ReportItemGenerated(ReportDetails);
                }

                if (IncludeTotalColumn)
                {
                    var herdGroups = herd.GroupBy(a => a.HerdName);
                    var herdResult = herdGroups.Select(group => new
                    {
                        Group = group.Key,
                        Info = new HerdReportItemGeneratedEventArgs
                        {
                            TimeStep = timestep,
                            Breed = "All",
                            Herd = group.Key,
                            Sex = "All",
                            Group = group.Key,
                            Number = group.Count(),
                            Age = group.Average(a => a.AgeInDays),
                            AgeInYears = group.Average(a => a.AgeInWholeYears),
                            AverageWeight = group.Average(a => a.Weight.Live),
                            AverageProportionOfHighWeight = group.Average(a => a.Weight.ProportionOfHighWeight),
                            AverageProportionOfNormalisedWeight = group.Average(a => a.Weight.RelativeCondition),
                            AverageIntake = group.Average(a => a.Intake.SolidsDaily.ActualForTimeStep(events.Interval)),
                            AverageMilkIntake = group.Average(a => (a.Intake.MilkDaily.ActualForTimeStep(events.Interval))),
                            AverageProportionPotentialIntake = group.Average(a => a.ProportionOfPotentialIntakeObtained),
                            AverageWeightGain = group.Average(a => a.Weight.LiveChange),
                            AdultEquivalents = group.Sum(a => a.Weight.AdultEquivalent),
                            NumberPregnant = group.OfType<RuminantFemale>().Where(a => a.IsPregnant).Count(),
                            NumberLactating = group.OfType<RuminantFemale>().Where(a => a.IsLactating).Count(),
                            NumberOfBirths = group.OfType<RuminantFemale>().Sum(a => a.NumberOfBirthsThisTimestep),
                            AverageIntakeDMD = group.Average(a => a.Intake.DMD),
                            AverageIntakeN = group.Average(a => a.Intake.NitrogenPercent),
                            AverageBodyConditionScore = group.Average(a => a.BodyConditionScore),
                        }
                    });
                    if (herdResult.Any())
                    {
                        ReportDetails = herdResult.FirstOrDefault().Info;
                        ReportItemGenerated(ReportDetails);
                    }
                }
            }
            else
            {
                // old classic approach

                // group by breed
                foreach (var breedGroup in herd.GroupBy(a => a.Breed))
                {
                    // group by herd
                    foreach (var herdGroup in breedGroup.GroupBy(a => a.HerdName))
                    {
                        // group by sex
                        foreach (var sexGroup in herdGroup.GroupBy(a => a.Sex))
                        {
                            // weaned
                            foreach (var ageGroup in sexGroup.OrderBy(a => a.AgeInDays).GroupBy(a => a.AgeInWholeYears))
                            {
                                ReportDetails = new HerdReportItemGeneratedEventArgs
                                {
                                    TimeStep = timestep,
                                    Breed = breedGroup.Key,
                                    Herd = herdGroup.Key,
                                    Age = Convert.ToInt32(ageGroup.Key, CultureInfo.InvariantCulture),
                                    Sex = sexGroup.Key.ToString(), //.Substring(0, 1),
                                    Number = ageGroup.Sum(a => a.Number),
                                    AverageWeight = ageGroup.Average(a => a.Weight.Live),
                                    AverageWeightGain = ageGroup.Average(a => a.Weight.LiveChange),
                                    AverageIntake = ageGroup.Average(a => (a.Intake.SolidsDaily.ActualForTimeStep(events.Interval))), // + a.MilkIntake)), //now daily/30.4;
                                    AverageMilkIntake = ageGroup.Average(a => (a.Intake.MilkDaily.ActualForTimeStep(events.Interval))),
                                    AdultEquivalents = ageGroup.Sum(a => a.Weight.AdultEquivalent)
                                };
                                if (sexGroup.Key == Sex.Female)
                                {
                                    ReportDetails.NumberPregnant = ageGroup.Cast<RuminantFemale>().Where(a => a.IsPregnant).Count();
                                    ReportDetails.NumberLactating = ageGroup.Cast<RuminantFemale>().Where(a => a.IsLactating).Count();
                                    ReportDetails.NumberOfBirths = ageGroup.Cast<RuminantFemale>().Sum(a => a.NumberOfBirthsThisTimestep);
                                }
                                else
                                {
                                    ReportDetails.NumberPregnant = 0;
                                    ReportDetails.NumberLactating = 0;
                                    ReportDetails.NumberOfBirths = 0;
                                }

                                ReportItemGenerated(ReportDetails);

                                // reset birth count
                                if (sexGroup.Key == Sex.Female)
                                    ageGroup.Cast<RuminantFemale>().ToList().ForEach(a => a.NumberOfBirthsThisTimestep = 0);
                            }
                        }
                    }
                }
            }
        }
    }


    /// <summary>
    /// Represents style for reporting groups in Summarize ruminant herd.
    /// </summary>
    public enum SummarizeRuminantHerdStyle
    {
        /// <summary>
        /// Use original method with age in years.
        /// </summary>
        Classic,
        /// <summary>
        /// Group by class.
        /// </summary>
        ByClass,
        /// <summary>
        /// Group by sex and class.
        /// </summary>
        BySexClass,
        /// <summary>
        /// Group by age in whole years.
        /// </summary>
        ByAgeYears,
        /// <summary>
        /// Group by age in months .
        /// </summary>
        ByAgeMonths,
        /// <summary>
        /// Group by age in whole years and class .
        /// </summary>
        ByAgeYearsClass
    }


    /// <summary>
    /// Represents herd report item event data.
    /// </summary>
    [Serializable]
    public class HerdReportItemGeneratedEventArgs : EventArgs
    {
        /// <summary>
        /// Gets or sets the time step index.
        /// </summary>
        public int TimeStep { get; set; }

        /// <summary>
        /// Gets or sets the breed of individuals.
        /// </summary>
        public string Breed { get; set; }

        /// <summary>
        /// Gets or sets the herd of individuals.
        /// </summary>
        public string Herd { get; set; }

        /// <summary>
        /// Gets or sets the value of age or class specified.
        /// </summary>
        public string Group { get; set; }

        /// <summary>
        /// Gets or sets the age of individuals (lower bound of year class).
        /// </summary>
        public double Age { get; set; }

        /// <summary>
        /// Gets or sets the age of individuals in whole years.
        /// </summary>
        public double AgeInYears { get; set; }

        /// <summary>
        /// Gets or sets the sex of individuals.
        /// </summary>
        public string Sex { get; set; }

        /// <summary>
        /// Gets or sets the location of individuals.
        /// </summary>
        public string Location { get; set; }

        /// <summary>
        /// Gets or sets the number of individuals.
        /// </summary>
        public double Number { get; set; }

        /// <summary>
        /// Gets or sets the average weight of individuals.
        /// </summary>
        public double AverageWeight { get; set; }

        /// <summary>
        /// Gets or sets the average weight gain of individuals.
        /// </summary>
        public double AverageWeightGain { get; set; }

        /// <summary>
        /// Gets or sets the average proportion of weight to height weight.
        /// </summary>
        public double AverageProportionOfHighWeight { get; set; }

        /// <summary>
        /// Gets or sets the average proportion of weight to normalised weight.
        /// </summary>
        public double AverageProportionOfNormalisedWeight { get; set; }

        /// <summary>
        /// Gets or sets the average body condition score.
        /// </summary>
        public double AverageBodyConditionScore { get; set; }

        /// <summary>
        /// Gets or sets the average intake of individuals.
        /// </summary>
        public double AverageIntake { get; set; }

        /// <summary>
        /// Gets or sets the average milk intake of individuals.
        /// </summary>
        public double AverageMilkIntake { get; set; }

        /// <summary>
        /// Gets or sets the average proportion intake of potential intake.
        /// </summary>
        public double AverageProportionPotentialIntake { get; set; }

        /// <summary>
        /// Gets or sets the adult equivalent of individuals.
        /// </summary>
        public double AdultEquivalents { get; set; }

        /// <summary>
        /// Gets or sets the births of individual.
        /// </summary>
        public int NumberOfBirths { get; set; }

        /// <summary>
        /// Gets or sets the number pregnant.
        /// </summary>
        public int NumberPregnant { get; set; }

        /// <summary>
        /// Gets or sets the number lactating.
        /// </summary>
        public int NumberLactating { get; set; }

        /// <summary>
        /// Gets or sets the average DMD of intake of individuals.
        /// </summary>
        public double AverageIntakeDMD { get; set; }

        /// <summary>
        /// Gets or sets the average N content of intake of individuals.
        /// </summary>
        public double AverageIntakeN { get; set; }

        /// <summary>
        /// Gets or sets the the number of individuals that moved from the previous ruminant class.
        /// </summary>
        public int NumberFromPreviousClass { get; set; }
    }

}


