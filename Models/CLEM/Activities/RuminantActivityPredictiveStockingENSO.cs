using APSIM.Shared.Utilities;
using Models.Core;
using Models.CLEM.Resources;
using Models.CLEM.Interfaces;
using Models.CLEM.Extras;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using Models.Core.Attributes;
using System.Globalization;
using Models.CLEM.Groupings;
using Newtonsoft.Json;
using APSIM.Numerics;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Represents performs herd adjustments using predictive stocking and ENSO predictions.
    /// </summary>
    /// <remarks>
    /// Note: This component is not fully checked and should be fully tested before use.
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Manage ruminant stocking based on predicted seasonal outlooks")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Activities/Ruminant/RuminantPredictiveStockingENSO.htm")]
    public class RuminantActivityPredictiveStockingENSO: CLEMRuminantActivityBase, IHandlesActivityCompanionModels
    {
        /// <summary>Represents the <c>clock</c> value.</summary>
        [Link]
        private readonly IClock clock = null;
        
        /// <summary>Cached value used for pasture to stocking change el nino.</summary>
        private Relationship pastureToStockingChangeElNino;
        
        /// <summary>Cached value used for pasture to stocking change la nina.</summary>
        private Relationship pastureToStockingChangeLaNina;

        /// <summary>Current restock to skip value.</summary>
        private double restockToSkip = 0;
        
        /// <summary>Current restock to do value.</summary>
        private double restockToDo = 0;
        
        /// <summary>Current destock to skip value.</summary>
        private double destockToSkip = 0;
        
        /// <summary>Current destock to do value.</summary>
        private double destockToDo = 0;
        
        /// <summary>Cached collection of unique individuals.</summary>
        private IEnumerable<Ruminant> uniqueIndividuals;
        
        /// <summary>Cached collection of filter groups.</summary>
        private IEnumerable<RuminantGroup> filterGroups = [];
        
        /// <summary>Represents the <c>paddockName</c> value.</summary>
        private List<(string paddockName, double AE, double AeChange)> paddockChanges;
        
        /// <summary>Cached collection of paddocks.</summary>
        private IEnumerable<GrazeFoodStoreType> paddocks;
        
        /// <summary>Name used for full file.</summary>
        private string fullFilename;
        
        /// <summary>Represents the <c>DateTime</c> value.</summary>
        private Dictionary<DateTime, double> ForecastSequence;

        /// <summary>
        /// Gets or sets the name of file containing SOI measure from BOM http://www.bom.gov.au/climate/influences/timeline/.
        /// </summary>
        /// <remarks>
        /// The file should contain monthly SOI values with the format: Year Jan Feb Mar 1876 11 0.2 -3 +ve LaNina -ve
        /// El Nino.
        /// </remarks>
        [Description("SOI monthly data file")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "SOI monthly data filename required")]
        [Core.Display(Type = DisplayType.FileName)]
        public string MonthlySOIFile { get; set; }

        /// <summary>
        /// Gets or sets the number of previous months to consider.
        /// </summary>
        [Description("Number of months to assess")]
        [Required, GreaterThanValue(0)]
        public int AssessMonths { get; set; }

        /// <summary>
        /// Gets or sets the mean SOI value before considered La Niña.
        /// </summary>
        [Description("SOI cutoff before considered La Niña")]
        [Required, GreaterThanEqualValue(0)]
        public double SOIForLaNina { get; set; }

        /// <summary>
        /// Gets or sets the mean SOI value before considered El Niño.
        /// </summary>
        [Description("SOI cutoff (-ve) before considered El Niño")]
        [Required, GreaterThanEqualValue(0)]
        public double SOIForElNino { get; set; }

        /// <summary>
        /// Gets or sets the minimum estimated feed (kg/ha) before restocking.
        /// </summary>
        [Description("Minimum estimated feed (kg/ha) before restocking")]
        [Required, GreaterThanEqualValue(0)]
        public double MinimumFeedBeforeRestock { get; set; }

        /// <summary>
        /// Gets the calculated adult equivalents (AE) to destock.
        /// </summary>
        [JsonIgnore]
        public double AeToDestock { get; private set; }

        /// <summary>
        /// Gets the adult equivalents (AE) destocked.
        /// </summary>
        [JsonIgnore]
        public double AeDestocked { get; private set; }

        /// <summary>
        /// Gets the adult equivalents (AE) destock shortfall.
        /// </summary>
        public double AeShortfall { get { return AeToDestock - AeDestocked; } }

        /// <summary>
        /// Gets the calculated adult equivalents (AE) to restock.
        /// </summary>
        [JsonIgnore]
        public double AeToRestock { get; private set; }

        /// <summary>
        /// Gets the adult equivalents (AE) restocked.
        /// </summary>
        [JsonIgnore]
        public double AeRestocked { get; private set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantActivityPredictiveStockingENSO"/> class.
        /// </summary>
        public RuminantActivityPredictiveStockingENSO()
        {
            AllocationStyle = ResourceAllocationStyle.Manual;
        }

        /// <summary>Provides predict the ENSO measures.</summary>
        /// <returns>The <see cref="ENSOState"/> value.</returns>
        private ENSOState GetENSOMeasure()
        {
            // gets the average monthly Southern Oscillation Index from last six months
            // won't work for start of record (1876)
            // if average >= 7 assumed La Nina. If <= 7 El Nino, else Neutral
            // http://www.bom.gov.au/climate/influences/timeline/

            DateTime date = new(clock.Today.Year, clock.Today.Month, 1);
            int monthsAvailable = ForecastSequence.Where(a => a.Key >= date && a.Key <= date.AddMonths(-6)).Count();
            // get sum of previous 6 months
            double ensoValue = ForecastSequence.Where(a => a.Key >= date && a.Key <= date.AddMonths(-6)).Sum(a => a.Value);
            // get average SIOIndex
            ensoValue /= monthsAvailable;
            if (ensoValue <= SOIForElNino)
            {
                return ENSOState.ElNino;
            }
            else if (ensoValue >= SOIForLaNina)
            {
                return ENSOState.LaNina;
            }
            else
            {
                return ENSOState.Neutral;
            }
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
                "Relationship" => new LabelsForCompanionModels(
                                        identifiers: [
                                            "PastureToStockingChangeElNino",
                                            "PastureToStockingChangeLaNina"
                                        ],
                                        measures: []
                                        ),
                "ActivityFee" or "LabourRequirement" => new LabelsForCompanionModels(
                                        identifiers: [
                                            "Destock required",
                                            "Restock required"
                                        ],
                                        measures: [
                                            "fixed",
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
            ForecastSequence = [];

            Simulation simulation = Structure.FindParent<Simulation>(recurse: true);
            if (simulation != null)
            {
                fullFilename = PathUtilities.GetAbsolutePath(MonthlySOIFile, simulation.FileName);
            }
            else
            {
                fullFilename = MonthlySOIFile;
            }

            if (File.Exists(fullFilename))
            {
                using StreamReader ensoStream = new(MonthlySOIFile);
                string line = "";
                while ((line = ensoStream.ReadLine()) != null)
                {
                    if (!line.StartsWith("Year"))
                    {
                        string[] items = line.Split(' ');
                        for (int i = 1; i < items.Length; i++)
                        {
                            ForecastSequence.Add(
                                new DateTime(Convert.ToInt16(items[0]), Convert.ToInt16(i, CultureInfo.InvariantCulture), 1),
                                Convert.ToDouble(items[i], CultureInfo.InvariantCulture)
                                );
                        }
                    }
                }
            }
            else
            {
                Summary.WriteMessage(this, String.Format("Could not find ENSO-SOI datafile [x={0}] for [a={1}]", MonthlySOIFile, Name), MessageType.Error);
            }

            InitialiseHerd(false, true);

            pastureToStockingChangeElNino = Structure.FindChildren<Relationship>().Where(a => a.Identifier == "PastureToStockingChangeElNino").FirstOrDefault();
            pastureToStockingChangeLaNina = Structure.FindChildren<Relationship>().Where(a => a.Identifier == "PastureToStockingChangeLaNina").FirstOrDefault();

            filterGroups = GetCompanionModelsByIdentifier<RuminantGroup>(true, false);
            var grazeFoodStore = Resources.FindResourceGroup<GrazeFoodStore>();
            if (grazeFoodStore != null)
            {
                paddocks = Structure.FindChildren<GrazeFoodStoreType>(relativeTo: grazeFoodStore);
            }

            paddockChanges = [];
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
            paddockChanges.Clear();
            AeToDestock = 0;
            AeDestocked = 0;
            AeToRestock = 0;
            AeRestocked = 0;
            restockToSkip = 0;
            restockToDo = 0;
            destockToSkip = 0;
            destockToDo = 0;
            IEnumerable<Ruminant> herd = GetIndividuals<Ruminant>(GetRuminantHerdSelectionStyle.AllOnFarm).Where(a => (a.Location ?? "") != "");
            uniqueIndividuals = GetUniqueIndividuals<Ruminant>(filterGroups, herd, Structure);

            // Get ENSO forecast for current time
            ENSOState forecastEnsoState = GetENSOMeasure();

            foreach (GrazeFoodStoreType pasture in paddocks)
            {
                IEnumerable<Ruminant> paddockIndividuals = uniqueIndividuals.Where(a => a.Location == pasture.Name);

                double aELocationNeeded = 0;

                // total adult equivalents of all breeds on pasture for utilisation
                double totalAE = paddockIndividuals.Sum(a => a.Weight.AdultEquivalent);
                // determine AE marked for sale and purchase of managed herd
                double markedForSaleAE = paddockIndividuals.Where(a => a.IsReadyForSale).Sum(a => a.Weight.AdultEquivalent);
                double purchaseAE = HerdResource.PurchaseIndividuals.Where(a => a.Location == pasture.Name).Sum(a => a.Weight.AdultEquivalent);

                double herdChange = 1.0;
                bool relationshipFound = false;
                switch (forecastEnsoState)
                {
                    case ENSOState.Neutral:
                        break;
                    case ENSOState.ElNino:
                        if (pastureToStockingChangeElNino is not null)
                        {
                            double kgha = pasture.TonnesPerHectare * 1000;
                            herdChange = pastureToStockingChangeElNino.SolveY(kgha);
                            relationshipFound = true;
                        }
                        break;
                    case ENSOState.LaNina:
                        if (pastureToStockingChangeLaNina is not null)
                        {
                            double kgha = pasture.TonnesPerHectare * 1000;
                            herdChange = pastureToStockingChangeLaNina.SolveY(kgha);
                            relationshipFound = true;
                        }
                        break;
                    default:
                        break;
                }
                if (!relationshipFound)
                {
                    string warn = $"No pasture biomass to herd change proportion [Relationship] provided for {((forecastEnsoState == ENSOState.ElNino) ? "El NiÃ±o" : "La NiÃ±a")} phase in [a={Name}]\r\nNo stock management will be performed in this phase.";
                    Status = ActivityStatus.Warning;
                    Warnings.CheckAndWrite(warn, Summary, this, MessageType.Warning);
                }

                if (MathUtilities.IsGreaterThan(herdChange, 1.0))
                {
                    aELocationNeeded = Math.Max(0, (totalAE * herdChange) - purchaseAE);
                    AeToRestock += aELocationNeeded;
                    paddockChanges.Add((pasture.Name, totalAE, aELocationNeeded));
                }
                else if (MathUtilities.IsLessThan(herdChange, 1.0))
                {
                    aELocationNeeded = Math.Max(0, (totalAE * (1 - herdChange)) - markedForSaleAE);
                    AeToDestock += aELocationNeeded;
                    paddockChanges.Add((pasture.Name, totalAE, -1*aELocationNeeded));
                }
                else
                {
                    paddockChanges.Add((pasture.Name, 0, 0));
                }
            }

            // provide updated units of measure for companion models
            foreach (var valueToSupply in valuesForCompanionModels)
            {
                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.identifier switch
                {
                    "Destock required" => valueToSupply.Key.unit switch
                    {
                        "fixed" => 1,
                        "per AE" => AeToDestock,
                        _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                    },
                    "Restock required" => valueToSupply.Key.unit switch
                    {
                        "fixed" => 1,
                        "per AE" => (double?)AeToRestock,
                        _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                    },
                    _ => throw new NotImplementedException(UnknownCompanionModelErrorText(this, valueToSupply.Key)),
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
                var destockShort = shortfalls.Where(a => a.CompanionModelDetails.identifier == "Destock required").FirstOrDefault();
                if (destockShort != null)
                {
                    destockToSkip = Convert.ToInt32(destockToDo * (1 - destockShort.Available / destockShort.Required));
                    if (destockToSkip == destockToDo)
                    {
                        Status = ActivityStatus.Warning;
                        AddStatusMessage("Resource shortfall prevented destocking");
                    }
                }

                var restockShort = shortfalls.Where(a => a.CompanionModelDetails.identifier == "Restock required").FirstOrDefault();
                if (restockShort != null)
                {
                    restockToSkip = Convert.ToInt32(restockToDo * (1 - restockShort.Available / restockShort.Required));
                    if (restockToSkip == restockToDo)
                    {
                        Status = ActivityStatus.Warning;
                        AddStatusMessage("Resource shortfall prevented restocking");
                    }
                }
            }
        }

        /// <inheritdoc/>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            // TODO: allow movement of animals between paddocks if this will solve the problem

            // destocking needed
            double destockDone = 0;
            if (MathUtilities.IsPositive(destockDone))
            {
                foreach (var (paddockName, AE, AeChange) in paddockChanges.Where(a => MathUtilities.IsNegative(a.AeChange)))
                {
                    HerdResource.PurchaseIndividuals.RemoveAll(a => a.Location == paddockName);

                    foreach (Ruminant ruminant in uniqueIndividuals.Where(a => a.Location == paddockName).ToList())
                    {
                        if (MathUtilities.IsLessThanOrEqual(destockDone, destockToDo - destockToSkip))
                        {
                            destockDone = 0;
                            break;
                        }

                        if (ruminant.SaleFlag != HerdChangeReason.DestockSale)
                        {
                            destockDone += ruminant.Weight.AdultEquivalent;
                            ruminant.SaleFlag = HerdChangeReason.DestockSale;
                        }
                    }
                }
                AeDestocked = destockDone;
            }

            // restocking
            double restockDone = 0;
            if (MathUtilities.IsPositive(restockDone))
            {
                foreach (var (paddockName, AE, AeChange) in paddockChanges.Where(a => MathUtilities.IsPositive(a.AeChange)))
                {
                    // ensure min pasture for restocking
                    GrazeFoodStoreType pasture = paddocks.Where(a => a.Name == paddockName).FirstOrDefault();
                    if (pasture != null && MathUtilities.IsGreaterThanOrEqual(pasture.TonnesPerHectare * 1000, MinimumFeedBeforeRestock))
                    {
                        var specifyComponents = Structure.FindChildren<SpecifyRuminant>();
                        if (!specifyComponents.Any())
                        {
                            string warn = $"No [f=SpecifyRuminant]s were provided in [a={Name}]\r\nNo restocking will be performed.";
                            Status = ActivityStatus.Warning;
                            Warnings.CheckAndWrite(warn, Summary, this, MessageType.Warning);
                        }

                        // buy animals specified in restock ruminant groups
                        foreach (SpecifyRuminant item in specifyComponents)
                        {
                            double sumAE = 0;
                            double aEToBuy = AeChange;
                            double limitAE = aEToBuy * item.Proportion;

                            while (MathUtilities.IsLessThanOrEqual(restockDone, restockToDo - restockToSkip) && MathUtilities.IsLessThan(sumAE, limitAE) && MathUtilities.IsPositive(aEToBuy))
                            {
                                Ruminant newIndividual = item.Details.CreateIndividuals(1, null, clock.Today).FirstOrDefault();
                                newIndividual.Location = pasture.Name;
                                newIndividual.Parameters = item.BreedType.Parameters;
                                newIndividual.DateOfPurchase = clock.Today;
                                newIndividual.SaleFlag = HerdChangeReason.RestockPurchase;

                                if (MathUtilities.FloatsAreEqual(newIndividual.Weight.Live, 0))
                                {
                                    throw new ApsimXException(this, $"Specified individual added during restock cannot have no weight in [{Name}]");
                                }

                                HerdResource.PurchaseIndividuals.Add(newIndividual);
                                double indAE = newIndividual.Weight.AdultEquivalent;
                                aEToBuy -= indAE;
                                sumAE += indAE;
                                restockDone += indAE;
                            }
                            if (MathUtilities.IsNegative(restockDone))
                                restockDone = 0;
                        }
                    }
                }
                AeRestocked = restockDone;
            }

            if (MathUtilities.IsPositive(destockDone + restockDone))
            {
                    SetStatusSuccessOrPartial(MathUtilities.FloatsAreEqual(destockToDo + restockToDo, destockDone + restockDone) == false);

                // TODO wire up add report status as per Predictive stocking
                // fire event to allow reporting of findings
            }
        }
    }

    /// <summary>
    /// Represents el Niño-Southern Oscillation (ENSO) state.
    /// </summary>
    public enum ENSOState
    {
        /// <summary>
        /// Neutral conditions.
        /// </summary>
        Neutral,
        /// <summary>
        /// El Nino conditions.
        /// </summary>
        ElNino,
        /// <summary>
        /// La Nina conditions.
        /// </summary>
        LaNina

    }

}


