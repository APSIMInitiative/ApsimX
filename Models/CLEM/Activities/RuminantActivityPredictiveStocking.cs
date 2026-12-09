using Models.Core;
using Models.CLEM.Resources;
using Models.CLEM.Interfaces;
using Models.CLEM.Extras;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Models.CLEM.Groupings;
using Models.Core.Attributes;
using System.IO;
using Newtonsoft.Json;
using APSIM.Numerics;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Represents performs herd destocking using forecast pasture availability.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Manage ruminant stocking during the dry season using predicted future pasture biomass")]
    [Version(1, 1, 0, "Used new event control for activities and allows multi-month decisions.")]
    [Version(1, 0, 3, "Avoids double accounting while removing individuals")]
    [Version(1, 0, 1, "")]
    [Version(1, 0, 2, "Updated assessment calculations and ability to report results")]
    [HelpUri(@"Content/Features/Activities/Ruminant/RuminantPredictiveStocking.htm")]
    [ModelAssociations(associatedModels: [typeof(RuminantParametersGeneral)], associationStyles: [ModelAssociationStyle.DescendentOfRuminantType])]
    public class RuminantActivityPredictiveStocking: CLEMRuminantActivityBase, IHandlesActivityCompanionModels
    {
        /// <summary>Represents the <c>events</c> value.</summary>
        [Link(IsOptional = true)]
        private readonly CLEMEvents events = null;

        /// <summary>Number to skip.</summary>
        private int numberToSkip = 0;
        
        /// <summary>Number to do.</summary>
        private int numberToDo = 0;
        
        /// <summary>Current amount to skip value.</summary>
        private double amountToSkip = 0;
        
        /// <summary>Current amount to do value.</summary>
        private double amountToDo = 0;
        
        /// <summary>Cached collection of unique individuals.</summary>
        private IEnumerable<Ruminant> uniqueIndividuals;
        
        /// <summary>Cached collection of filter groups.</summary>
        private IEnumerable<RuminantGroup> filterGroups = [];
        
        /// <summary>Represents the <c>paddockName</c> value.</summary>
        private List<(string paddockName, double number, double AE, double AeShortfall)> paddockShortfalls;
        
        /// <summary>Cached collection of paddocks.</summary>
        private IEnumerable<GrazeFoodStoreType> paddocks;

        /// <summary>
        /// Gets or sets a value specifying the last month for assessing dry season feed requirements.
        /// </summary>
        [Description("Last month for assessing dry season feed requirements")]
        [Required, Month]
        public MonthsOfYear LastAssessmentMonth { get; set; }

        /// <summary>
        /// Gets or sets the minimum estimated feed (kg/ha) allowed at end of period.
        /// </summary>
        [Description("Minimum estimated feed (kg/ha) allowed at end of period")]
        [Required, GreaterThanEqualValue(0)]
        public double FeedLowLimit { get; set; }

        /// <summary>
        /// Gets the predicted pasture biomass at end of assessment period.
        /// </summary>
        [JsonIgnore]
        public double PasturePredicted { get; private set; }

        /// <summary>
        /// Gets the predicted pasture shortfall at end of assessment period.
        /// </summary>
        public double PastureShortfall { get {return Math.Max(0, FeedLowLimit - PasturePredicted); } }

        /// <summary>
        /// Gets the AE to destock.
        /// </summary>
        [JsonIgnore]
        public double AeToDestock { get; private set; }

        /// <summary>
        /// Gets the AE destocked.
        /// </summary>
        [JsonIgnore]
        public double AeDestocked { get; private set; }

        /// <summary>
        /// Gets the destock shortfall.
        /// </summary>
        public double AeShortfall { get {return AeToDestock - AeDestocked; } }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantActivityPredictiveStocking"/> class.
        /// </summary>
        public RuminantActivityPredictiveStocking()
        {
            AllocationStyle = ResourceAllocationStyle.Manual;
        }

        /// <inheritdoc/>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "RuminantGroup" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: []
                                        ),
                "ActivityFee" or "LabourRequirement" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: [
                                            "fixed",
                                            "per head",
                                            "per AE"
                                        ]
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            AeToDestock = 0;
            AeDestocked = 0;
            InitialiseHerd(false, true);
            filterGroups = GetCompanionModelsByIdentifier<RuminantGroup>(true, false);
            var grazeFoodStore = Resources.FindResourceGroup<GrazeFoodStore>();
            if (grazeFoodStore != null)
            {
                paddocks =Structure.FindChildren<GrazeFoodStoreType>(relativeTo: grazeFoodStore);
            }

            paddockShortfalls = [];
        }

        /// <inheritdoc/>
        [EventSubscribe("CLEMAnimalStock")]
        protected override void OnGetResourcesPerformActivity(object sender, EventArgs e)
        {
            ManageActivityResourcesAndTasks();
        }

        /// <inheritdoc/>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            paddockShortfalls.Clear();
            AeToDestock = 0;
            AeDestocked = 0;
            numberToDo = 0;
            numberToSkip = 0;
            amountToDo = 0;
            amountToSkip = 0;
            IEnumerable<Ruminant> herd = GetIndividuals<Ruminant>(GetRuminantHerdSelectionStyle.NotMarkedForSale).Where(a => (a.Location ?? "") != "");
            uniqueIndividuals = GetUniqueIndividuals<Ruminant>(filterGroups, herd, Structure);
            numberToDo = uniqueIndividuals?.Count() ?? 0;

            int monthsToAssess = 0;
            if (events.Clock.Today.Month > (int)LastAssessmentMonth)
            {
                monthsToAssess = 12 - events.Clock.Today.Month + (int)LastAssessmentMonth;
            }
            else
            {
                monthsToAssess  = (int)LastAssessmentMonth - events.Clock.Today.Month;
            }

            foreach (GrazeFoodStoreType pasture in paddocks)
            {
                IEnumerable<Ruminant> paddockIndividuals = uniqueIndividuals.Where(a => a.Location == pasture.Name);

                // if animals present in paddock
                if (paddockIndividuals.Any())
                {
                    // total adult equivalents not marked for sale of all breeds on pasture for utilisation
                    double totalAE = paddockIndividuals.Sum(a => a.Weight.AdultEquivalent);

                    double shortfallAE = 0;
                    // Determine total feed requirements for dry season for all ruminants on the pasture
                    // We assume that all ruminant have the BaseAnimalEquivalent to the specified herd

                    double pastureBiomass = pasture.AmountAvailable;

                    // Adjust fodder balance for detachment rate (6%/month in NABSA, user defined in CLEM, 3%)
                    // AL found the best estimate for AAsh Barkly example was 2/3 difference between detachment and carryover detachment rate with average 12month pool ranging from 10 to 96% and average 46% of total pasture.
                    double detachRate = pasture.DetachRate + ((pasture.CarryoverDetachRate - pasture.DetachRate) * 0.66);
                    // Assume a consumption rate of 2% of body weight.
                    double feedRequiredAE = paddockIndividuals.FirstOrDefault().Parameters.General.BaseAnimalEquivalent * 0.02 * events.Interval; //  2% of AE animal per day
                    for (int i = 0; i < monthsToAssess; i++)
                    {
                        // only include detachment if current biomass is positive, not already overeaten
                        if (MathUtilities.IsPositive(pastureBiomass))
                        {
                            pastureBiomass *= (1.0 - detachRate);
                        }

                        if (i > 0) // not in current month as already consumed by this time.
                        {
                            pastureBiomass -= (feedRequiredAE * totalAE);
                        }
                    }

                    // Shortfall in Fodder in kg per hectare
                    // pasture at end of period in kg/ha
                    double pastureShortFallKgHa = pastureBiomass / pasture.Manager.Area;
                    PasturePredicted = pastureShortFallKgHa;
                    // shortfall from low limit
                    pastureShortFallKgHa = Math.Max(0, FeedLowLimit - pastureShortFallKgHa);
                    // Shortfall in Fodder in kg for paddock
                    double pastureShortFallKg = pastureShortFallKgHa * pasture.Manager.Area;

                    if (MathUtilities.IsPositive(pastureShortFallKg))
                    {
                        // number of AE to sell to balance shortfall_kg over entire season
                        shortfallAE = pastureShortFallKg / (feedRequiredAE * monthsToAssess);
                        AeToDestock += shortfallAE;
                        int number = paddockIndividuals.Count();
                        numberToDo += number;
                        amountToDo += totalAE;
                        paddockShortfalls.Add((pasture.Name, number, totalAE, shortfallAE));
                    }
                    else
                    {
                        paddockShortfalls.Add((pasture.Name, 0, 0, 0));
                    }

                }
            }

            // provide updated measure for companion models
            foreach (var valueToSupply in valuesForCompanionModels)
            {
                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.unit switch
                {
                    "fixed" => 1,
                    "per head" => numberToDo,
                    "per AE" => amountToDo,
                    _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                };
            }
            return null;
        }

        /// <inheritdoc/>
        protected override void AdjustResourcesForTimestep()
        {
            IEnumerable<ResourceRequest> shortfalls = MinimumShortfallProportion();
            if (shortfalls.Any())
            {
                // find shortfall by identifiers as these may have different influence on outcome
                var numberShort = shortfalls.Where(a => a.CompanionModelDetails.identifier == "Destock required" && a.CompanionModelDetails.unit != "per head").FirstOrDefault();
                if (numberShort != null)
                {
                    numberToSkip = Convert.ToInt32(numberToDo * (1 - numberShort.Available / numberShort.Required));
                    if (numberToSkip == numberToDo)
                    {
                        Status = ActivityStatus.Warning;
                        AddStatusMessage("Resource shortfall prevented destocking");
                    }
                }

                var amountShort = shortfalls.Where(a => a.CompanionModelDetails.identifier == "Destock required" && a.CompanionModelDetails.unit == "per AE").FirstOrDefault();
                if (amountShort != null)
                {
                    amountToSkip = Convert.ToInt32(amountToDo * (1 - amountShort.Available / amountShort.Required));
                    if (MathUtilities.FloatsAreEqual(amountToSkip, amountToDo))
                    {
                        Status = ActivityStatus.Warning;
                        AddStatusMessage("Resource shortfall prevented destocking");
                    }
                }
            }
        }

        /// <inheritdoc/>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            double amountDone = amountToDo - amountToSkip;
            if (numberToDo - numberToSkip > 0)
            {
                int number = 0;

                // remove all potential purchases from list as they can't be supported.
                // This does not change the shortfall AE as they were not counted in TotalAE pressure.
                foreach (GrazeFoodStoreType pasture in paddocks)
                {
                    HerdResource.PurchaseIndividuals.RemoveAll(a => a.Location == pasture.Name);
                }

                // move to underutilised paddocks
                // TODO: This can be added later as an activity including spelling

                foreach (GrazeFoodStoreType pasture in paddocks)
                {
                    foreach (Ruminant ruminant in uniqueIndividuals.SkipLast(numberToSkip).Where(a => a.Location == pasture.Name).ToList())
                    {
                        if (MathUtilities.IsLessThanOrEqual(amountDone, 0))
                        {
                            amountDone = 0;
                            break;
                        }
                        if (ruminant.SaleFlag != HerdChangeReason.DestockSale)
                        {
                            amountDone -= ruminant.Weight.AdultEquivalent;
                            ruminant.SaleFlag = HerdChangeReason.DestockSale;
                            number++;
                        }
                    }
                }

                AeDestocked = amountDone;
                SetStatusSuccessOrPartial(number == numberToDo && MathUtilities.FloatsAreEqual(amountDone, amountToDo) == false);

                // fire event to allow reporting of findings
                OnReportStatus(new EventArgs());
            }
        }

        /// <inheritdoc/>
        public event EventHandler ReportStatus;

        /// <inheritdoc/>
        protected void OnReportStatus(EventArgs e)
        {
            ReportStatus?.Invoke(this, e);
        }
    }
}


