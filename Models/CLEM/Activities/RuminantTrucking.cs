using Models.Core;
using Models.CLEM.Resources;
using Models.CLEM.Interfaces;
using Models.CLEM.Extras;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Models.Core.Attributes;
using Models.CLEM.Groupings;
using Newtonsoft.Json;
using APSIM.Numerics;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Provides the loading and trucking of ruminants being purchased or sold.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantActivityBuySell))]
    [Description("Provides trucking settings for the purchase and sale of individuals with costs and emissions included")]
    [Version(1, 1, 1, "Release of trucking")]
    [HelpUri(@"Content/Features/Activities/Ruminant/Trucking.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantTrucking : CLEMRuminantActivityBase, IHandlesActivityCompanionModels, IActivityCompanionModel
    {
        /// <summary>Number to do.</summary>
        private int numberToDo;
        
        /// <summary>Current parent number to do value.</summary>
        private int parentNumberToDo;
        
        /// <summary>Cached collection of filter groups.</summary>
        private IEnumerable<RuminantGroup> filterGroups;
        
        /// <summary>Cached collection of individuals to be trucked.</summary>
        private List<Ruminant> individualsToBeTrucked;
        
        /// <summary>Cached value used for parent buy sell activity.</summary>
        private RuminantActivityBuySell parentBuySellActivity;
        
        /// <summary>Represents the <c>trucks</c> value.</summary>
        private (double trucks, double loadUnits, double vehicleMass, double payload, int individualsTransported) truckDetails;

        /// <inheritdoc/>
        [Category("Farm", "General")]
        [Description("Purchase or sales identifier")]
        [Core.Display(Type = DisplayType.DropDown, Values = "ParentSuppliedIdentifiers", VisibleCallback = "ParentSuppliedIdentifiersPresent")]
        public string Identifier { get; set; }

        /// <summary>
        /// Gets or sets the distance to market.
        /// </summary>
        [Category("Farm", "General")]
        [Description("Travel distance (km)")]
        [Required, GreaterThanValue(0)]
        public double DistanceToMarket { get; set; }

        /// <summary>
        /// Gets or sets the number of animals per load unit (i.e. deck or pod).
        /// </summary>
        [Category("Farm", "Load rules")]
        [Description("Number of animals per load unit (deck/pod)")]
        [Required, GreaterThanValue(0)]
        public double NumberPerLoadUnit { get; set; }

        /// <summary>
        /// Gets or sets the minimum load units per truck.
        /// </summary>
        [Category("Farm", "Load rules")]
        [Description("Minimum load units (deck/pod) per truck (0 any)")]
        [Required, GreaterThanEqualValue(0)]
        public double MinimumLoadUnitsPerTruck { get; set; }

        /// <summary>
        /// Gets or sets the maximum load units per truck.
        /// </summary>
        [Category("Farm", "Load rules")]
        [Description("Maximum load units (deck/pod) per truck")]
        [Required, GreaterThanValue(0)]
        public double MaximumLoadUnitsPerTruck { get; set; }

        /// <summary>
        /// Gets or sets the number of load units for each trailer.
        /// </summary>
        [Category("Farm", "Load rules")]
        [Description("Load units (deck/pod) per trailer")]
        [Required, GreaterThanValue(0)]
        public double[] LoadUnitsPerTrailer { get; set; }

        /// <summary>
        /// Gets or sets the aggregate trailer mass (trailer mass + towball load) for each trailer.
        /// </summary>
        [Category("Vehicle mass", "")]
        [Description("Aggregate Trailer Mass (ATM)")]
        [Required, GreaterThanEqualValue(0)]
        public double[] AggregateTrailerMass { get; set; }

        /// <summary>
        /// Gets or sets the truck tare mass.
        /// </summary>
        [Category("Vehicle mass", "")]
        [Description("Truck Tare Mass (avg fuel)")]
        [Required, GreaterThanEqualValue(0)]
        public double TruckTareMass { get; set; }

        /// <summary>
        /// Gets or sets the minimum number of load units before transporting.
        /// </summary>
        /// <remarks>
        /// A value of 0 represents continuous loading of load units.
        /// </remarks>
        [Category("Farm", "Load rules")]
        [Description("Minimum load units before transporting (0 continuous)")]
        [Required, GreaterThanEqualValue(0)]
        public double MinimumLoadUnitsBeforeTransporting { get; set; }

        /// <summary>
        /// Gets or sets the minimum number of load units before adding a trailer if available.
        /// </summary>
        /// <remarks>
        /// A value of 0 represents continuous loading of trailers until the maximum load units per truck is reached.
        /// </remarks>
        [Category("Farm", "Load rules")]
        [Description("Minimum load units before adding trailer (0 continuous)")]
        [Required, GreaterThanEqualValue(0)]
        public double[] MinimumLoadUnitsBeforeAddTrailer { get; set; }

        /// <inheritdoc/>
        [JsonIgnore]
        public string Measure { get; set; }

        /// <summary>The relationship to calculate proportion of load per individual loading unit load limit (individuals, weight, floor area).</summary>
        [JsonIgnore]
        private Relationship weightToNumberPerLoadUnit;

        /// <summary>
        /// Gets the list of individuals remaining to be trucked in the current time step and task (buy or sell).
        /// </summary>
        [JsonIgnore]
        public IEnumerable<Ruminant> IndividualsToBeTrucked { get { return individualsToBeTrucked; } }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantTrucking"/> class.
        /// </summary>
        public RuminantTrucking()
        {
            AllocationStyle = ResourceAllocationStyle.Manual;
        }

        /// <inheritdoc/>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "Relationship" => new LabelsForCompanionModels(
                                        identifiers:
                                        [
                                            "Live weight to load unit size"
                                        ],
                                        measures: []
                                        ),
                "RuminantGroup" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: []
                                        ),
                "ActivityFee" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: [
                                            "fixed",
                                            "per head",
                                            "per truck",
                                            "per km trucked",
                                            "per load (deck/pod)",
                                            "per tonne km",
                                        ]
                                        ),
                "LabourRequirement" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: [
                                            "fixed",
                                            "per truck",
                                            "per km trucked",
                                            "per load (deck/pod)",
                                        ]
                                        ),
                "GreenhouseGasActivityEmission" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: [
                                            "fixed",
                                            "per truck",
                                            "per km trucked",
                                            "per tonne km",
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
            InitialiseHerd(false, true);
            filterGroups = GetCompanionModelsByIdentifier<RuminantGroup>(false, true);

            weightToNumberPerLoadUnit = GetCompanionModelsByIdentifier<Relationship>(false, false, "Live weight to load unit size")?.FirstOrDefault()??null;

            parentBuySellActivity = Parent as RuminantActivityBuySell;
        }

        /// <inheritdoc/>
        public override void PrepareForTimestep()
        {
        }

        /// <inheritdoc/>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            ResourceRequestList.Clear();

            // walk through all trucking and reduce parent unique individuals where necessary
            numberToDo = 0;

            // number provided by the parent for trucking
            parentNumberToDo = parentBuySellActivity.IndividualsToBeTrucked?.Count() ?? 0;

            individualsToBeTrucked = [.. GetUniqueIndividuals<Ruminant>(filterGroups.OfType<RuminantGroup>(), parentBuySellActivity.IndividualsToBeTrucked, Structure)];
            numberToDo = individualsToBeTrucked?.Count ?? 0;

            // work out how many can be trucked and return to parent of not trucked for next trucking settings if available.

            truckDetails = EstimateTrucking();

            foreach (var iChild in Structure.FindChildren<IActivityCompanionModel>().OfType<CLEMActivityBase>())
            {
                iChild.Status = (Status == ActivityStatus.Skipped)? ActivityStatus.NotNeeded: ((parentNumberToDo > 0) ? ActivityStatus.NotNeeded : ActivityStatus.NoTask);
            }

            parentBuySellActivity.IndividualsToBeTrucked = parentBuySellActivity.IndividualsToBeTrucked.Except(individualsToBeTrucked.Take(truckDetails.individualsTransported));

            foreach (var valueToSupply in valuesForCompanionModels)
            {
                int number = numberToDo;

                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.type switch
                {
                    "RuminantFeedGroup" => 0,
                    "LabourRequirement" => valueToSupply.Key.unit switch
                    {
                        "fixed" => 1,
                        "per truck" => truckDetails.trucks,
                        "per km trucked" => DistanceToMarket * truckDetails.trucks,
                        "per load (deck/pod)" => DistanceToMarket * (truckDetails.payload + truckDetails.vehicleMass),
                        _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                    },
                    "ActivityFee" => valueToSupply.Key.unit switch
                    {
                        "fixed" => 1,
                        "per head" => truckDetails.individualsTransported,
                        "per truck" => truckDetails.trucks,
                        "per km" => DistanceToMarket,
                        "per km trucked" => DistanceToMarket * truckDetails.trucks,
                        "per load (deck/pod)" => truckDetails.loadUnits,
                        "per tonne km" => DistanceToMarket * (truckDetails.payload + truckDetails.vehicleMass),
                        _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                    },
                    "GreenhouseGasActivityEmission" => valueToSupply.Key.unit switch
                    {
                        "fixed" => 1,
                        "per truck" => truckDetails.trucks,
                        "per km trucked" => DistanceToMarket * truckDetails.trucks,
                        "per tonne km" => (double?)(DistanceToMarket * (truckDetails.payload + truckDetails.vehicleMass)),
                        _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                    },
                    _ => throw new NotImplementedException(UnknownCompanionModelErrorText(this, valueToSupply.Key)),
                };
            }
            return ResourceRequestList;
        }

        /// <summary>Calculate trucks and loads required.</summary>
        /// <returns>
        /// A tuple with transport details (# trucks, # loadUnits, vehicle mass, payload, # individuals transported).
        /// </returns>
        /// <exception cref="ApsimXException">
        /// An exception if unable to truck all individuals due to resource shortfalls.
        /// </exception>
        private (double trucks, double loadUnits, double vehicleMass, double payload, int individualsTransported) EstimateTrucking()
        {
            bool loadingTruck = false;
            bool loadingTrailer = false;
            bool loadingUnit = false;

            double vehicleMass = 0;
            double totalUnits = 0;
            double unitLoad = 0;
            double individualContribution = 1 / NumberPerLoadUnit;
            double payload = 0;

            int trucks = 0;
            int indCnt = 0;
            int loadCnt = 0;
            int truckLoadCnt = 0;
            int trailerCnt = 0;
            int trailerId = 0;

            if (individualsToBeTrucked.Count == 0)
            {
                return (0, 0, 0, 0, 0);
            }

            double loadsRemaining = individualsToBeTrucked.Count / NumberPerLoadUnit;
            if (weightToNumberPerLoadUnit != null)
            {
                loadsRemaining = individualsToBeTrucked.Sum(a => 1 / weightToNumberPerLoadUnit.SolveY(a.Weight.Live));
            }

            // start filling trucks with individuals until any limits met.
            if (MathUtilities.IsGreaterThanOrEqual(loadsRemaining, MinimumLoadUnitsBeforeTransporting))
            {
                while (indCnt < individualsToBeTrucked.Count)
                {
                    if (!loadingTruck)
                    {
                        if (MathUtilities.IsGreaterThan(loadsRemaining, MinimumLoadUnitsPerTruck) && MathUtilities.IsGreaterThan(loadsRemaining, MinimumLoadUnitsBeforeAddTrailer[0]))
                        {
                            trucks++;
                            loadingTruck = true;
                            loadingTrailer = false;
                            loadCnt = 0;
                            truckLoadCnt = 0;
                            trailerCnt = 0;
                            trailerId = 0;
                            vehicleMass += TruckTareMass;
                        }
                        else
                        {
                            break;
                        }
                    }
                    else
                    {
                        if (!loadingTrailer)
                        {
                            if (MathUtilities.IsGreaterThan(loadsRemaining, MinimumLoadUnitsBeforeAddTrailer[trailerId]))
                            {
                                if (truckLoadCnt == MaximumLoadUnitsPerTruck)
                                {
                                    loadingTruck = false;
                                }
                                else if (truckLoadCnt < MaximumLoadUnitsPerTruck)
                                {
                                    // add trailer
                                    trailerCnt++;
                                    trailerId = Math.Min(trailerCnt, LoadUnitsPerTrailer.Length - 1);
                                    loadingTrailer = true;
                                    loadingUnit = false;
                                    vehicleMass += AggregateTrailerMass[trailerId];
                                    loadCnt = 0;
                                }
                            }
                            else
                            {
                                break;
                            }
                        }
                        else
                        {
                            if (!loadingUnit)
                            {
                                if (MathUtilities.IsLessThan(loadCnt, LoadUnitsPerTrailer[trailerId]))
                                {
                                    loadingUnit = true;
                                    loadCnt++;
                                    truckLoadCnt++;
                                    unitLoad = 0;
                                }
                                else
                                {
                                    loadingTrailer = false;
                                }
                            }
                            else
                            {
                                if (weightToNumberPerLoadUnit != null)
                                    individualContribution = 1 / weightToNumberPerLoadUnit.SolveY(individualsToBeTrucked[indCnt].Weight.Live);
                                if (MathUtilities.IsLessThanOrEqual(unitLoad + individualContribution, 1.0))
                                {
                                    unitLoad += individualContribution;
                                    totalUnits += individualContribution;
                                    payload += individualsToBeTrucked[indCnt].Weight.Live;

                                    indCnt++;
                                }
                                else
                                {
                                    loadingUnit = false;
                                }
                            }
                        }
                    }
                }
            }

            if (numberToDo > indCnt)
            {
                individualsToBeTrucked = [.. individualsToBeTrucked.Take(indCnt)];

                if (OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.ReportErrorAndStop)
                {
                    throw new ApsimXException(this, $"Unable to truck all required individuals [a={NameWithParent}]{Environment.NewLine}Adjust trucking rules or set OnPartialResourcesAvailableAction to [UseResourcesAvailable]");
                }
                else if (OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.SkipActivity && (indCnt == 0 || individualsToBeTrucked.Count > indCnt))
                {
                    AddStatusMessage("No individuals loaded");
                    Status = ActivityStatus.Skipped;
                    return (0, 0, 0, 0, 0);
                }
            }
            Status = ActivityStatus.NotNeeded;
            return (trucks, totalUnits, vehicleMass, payload, indCnt);
        }


        /// <inheritdoc/>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            if (parentNumberToDo > 0)
            {
                if (Status == ActivityStatus.Skipped)
                {
                    return;
                }

                if (numberToDo == truckDetails.individualsTransported)
                {
                    SetStatusSuccessOrPartial();
                }
                else
                {
                    if (truckDetails.individualsTransported == 0)
                    {
                        Status = ActivityStatus.Warning;
                        AddStatusMessage("No individuals loaded");
                    }
                    else
                    {
                        Status = ActivityStatus.Partial;
                    }
                }
            }
            else
            {
                Status = ActivityStatus.NoTask;
            }
        }
    }
}


