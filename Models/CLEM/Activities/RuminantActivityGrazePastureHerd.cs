using APSIM.Numerics;
using Docker.DotNet.Models;
using Models.CLEM.Extras;
using Models.CLEM.Groupings;
using Models.CLEM.Interfaces;
using Models.CLEM.Reporting;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Models.CLEM.Activities
{
    /// <summary>Provides grazing of a specified ruminant herd on a specified pasture.</summary>
    /// <remarks>
    /// <para>This activity is the finest level of will manage grazing specification requiring both the paddock.
    /// (<c>GrazeFoodStoreType</c>) and herd (<c>RuminantType</c>) to be specified.</para>
    /// <para>An instance of this activity is required for each combination of paddock and herd or use a single
    /// instance of <c>RuminantActivityGrazeAll</c> to automatically manage grazing across all paddocks.</para>
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Performs grazing of a specified herd and pasture (paddock)")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Activities/Ruminant/RuminantGraze.htm")]
    [ModelAssociations(associatedModels: [typeof(RuminantParametersGrazing)], associationStyles: [ModelAssociationStyle.DescendentOfRuminantType])]
    public class RuminantActivityGrazePastureHerd : CLEMRuminantActivityBase, IValidatableObject
    {
        /// <summary>Represents the <c>events</c> value.</summary>
        [Link]
        private readonly CLEMEvents events = null;
        
        /// <summary>Cached value used for pasture request.</summary>
        private ResourceRequest pastureRequest = null;
        
        /// <summary>Current shortfall reporting cutoff value.</summary>
        private double shortfallReportingCutoff = 0.01;
        
        /// <summary>Indicates whether is stand alone model.</summary>
        private bool isStandAloneModel = true;
        
        /// <summary>Represents the <c>shortHerdName</c> value.</summary>
        private readonly string shortHerdName = "";
        
        /// <summary>Cached collection of herd to feed.</summary>
        private List<Ruminant> herdToFeed = null;
        
        /// <summary>Cached value used for ind relative daily intake.</summary>
        private double[,] indRelativeDailyIntake;
        
        /// <summary>Cached value used for ind daily intake remaining.</summary>
        private double[] indDailyIntakeRemaining;
        
        /// <summary>Cached value used for ind daily green intake remaining.</summary>
        private double[] indDailyGreenIntakeRemaining;
        
        /// <summary>Current current herd demand value.</summary>
        private double currentHerdDemand = 0;
        
        /// <summary>Current current herd size value.</summary>
        private int currentHerdSize = 0;
        
        /// <summary>Cached value used for apsim link.</summary>
        private GrazeFoodStoreAPSIMLink apsimLink = null;

        /// <summary>
        /// Gets or sets the number of hours grazed.
        /// </summary>
        /// <remarks>
        /// <para>Number of hours grazed based on 8 hour grazing days.</para>
        /// </remarks>
        [Description("Number of hours grazed (based on 8 hr grazing day)")]
        [Required, Range(0, 8, ErrorMessage = "Value based on maximum 8 hour grazing day"), GreaterThanValue(0)]
        public double HoursGrazed { get; set; }

        /// <summary>
        /// Gets or sets the name of the pasture (paddock) to graze.
        /// </summary>
        [Description("GrazeFoodStore/pasture to graze")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Graze Food Store/pasture required")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { typeof(GrazeFoodStore) } })]
        public string GrazeFoodStoreTypeName { get; set; }

        /// <summary>
        /// Gets or sets the paddock (<c>GrazeFoodStoreType</c>) grazed.
        /// </summary>
        [JsonIgnore]
        public IGrazeFoodStoreType GrazeFoodStoreModel { get; set; }

        /// <summary>
        /// Gets or sets the name of the herd (<c>RuminantType</c>) to graze.
        /// </summary>
        [Description("Ruminant type to graze")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Ruminant Type required")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { typeof(RuminantHerd) } })]
        public string RuminantTypeName { get; set; }

        /// <summary>
        /// Gets or sets the ruminant herd (<c>RuminantType</c>) model grazed.
        /// </summary>
        [JsonIgnore]
        public RuminantType RuminantTypeModel { get; set; }

        /// <summary>
        /// Gets or sets the proportion of required graze that is available determined from parent arbitration.
        /// </summary>
        [JsonIgnore]
        public double GrazingCompetitionLimiter { get; set; } = 1.0;

        /// <summary>
        /// Gets or sets the biomass of pasture per hectare at start of allocation.
        /// </summary>
        [JsonIgnore]
        public double BiomassPerHectare { get; set; }

        /// <summary>
        /// Gets or sets the potential intake limiter based on the quality of pasture available.
        /// </summary>
        [JsonIgnore]
        public double PotentialIntakePastureQualityLimiter { get; set; } = 1.0;

        /// <summary>
        /// Gets or sets the potential intake limiter based on the biomass of available pasture.
        /// </summary>
        [JsonIgnore]
        public double PotentialIntakePastureBiomassLimiter { get; set; } = 1.0;

        /// <summary>
        /// Gets or sets the potential intake limiter based on the proportion of 8 hours grazing allowed.
        /// </summary>
        [JsonIgnore]
        public double PotentialIntakeGrazingTimeLimiter { get; set; } = 1.0;

        /// <summary>
        /// Gets or sets the potential intake limiter based on competition with other herds.
        /// </summary>
        [JsonIgnore]
        public double PotentialIntakeShortfallLimiter { get; set; } = 1.0;

        /// <summary>
        /// Gets or sets the potential intake limiter based on the proportion of green pasture available.
        /// </summary>
        [JsonIgnore]
        public double PotentialIntakeProportionGreenLimit { get; set; } = 1.0;

        /// <summary>
        /// Gets a combined intake limiter based on each of the potential intake limiters.
        /// </summary>
        [JsonIgnore]
        public double CombinedLimiter { get { return PotentialIntakePastureBiomassLimiter * PotentialIntakeGrazingTimeLimiter * PotentialIntakeShortfallLimiter * PotentialIntakePastureQualityLimiter; } }

        /// <summary>
        /// Gets or sets the daily biomass of pasture desired (Potential intake) by the herd (kg).
        /// </summary>
        [JsonIgnore]
        public double DailyPastureDesired { get; set; }

        /// <summary>
        /// Gets or sets the daily biomass of pasture required (Accounting for pasture biomass limiter) by the herd (kg).
        /// </summary>
        [JsonIgnore]
        public double DailyPastureRequired { get; set; }

        /// <summary>
        /// Gets or sets the daily biomass of pasture required by the herd (kg) including shortfall and proportion green limiter.
        /// </summary>
        [JsonIgnore]
        public double DailyPastureTaken { get; set; }

        /// <summary>
        /// Gets or sets a list of pasture pools (<c>FoodResourceStore</c>) available grouped into classes from which individuals feed in order of quality.
        /// </summary>
        [JsonIgnore]
        public List<FoodResourceStore> DigestiblePasturePoolGroups { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantActivityGrazePastureHerd"/> class.
        /// </summary>
        public RuminantActivityGrazePastureHerd()
        {
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantActivityGrazePastureHerd"/> class using details
        /// provided by a parent <c>RuminantActivityGrazePasture</c> class.
        /// </summary>
        public RuminantActivityGrazePastureHerd(RuminantActivityGrazePasture grazePasture, RuminantType herdType, string transactionCategory, Guid parentBasedUid)
        {
            shortHerdName = herdType.Name;
            RuminantTypeName = herdType.NameWithParent;
            GrazeFoodStoreTypeName = grazePasture.GrazeFoodStoreTypeName;
            HoursGrazed = grazePasture.HoursGrazed;
            Parent = grazePasture;
            Name = $"Graze_{grazePasture.GrazeFoodStoreModel.Name}_{herdType.Name}";
            OnPartialResourcesAvailableAction = grazePasture.OnPartialResourcesAvailableAction;
            TransactionCategory = transactionCategory;
            Status = ActivityStatus.NoTask;
            UniqueID = parentBasedUid;
            isStandAloneModel = false;
            Resources = grazePasture.Resources;
        }

        /// <summary>
        /// Provides provide the filters needed to select ruminants for this pasture-herd combination created.
        /// </summary>
        public void AddHerdLocationFilter()
        {
            // add ruminant activity filter group to ensure correct individuals are selected
            string location = GrazeFoodStoreModel.Name;
            if (location.Contains('.'))
            {
                location = location.Split('.')[1];
            }

            RuminantActivityGroup herdGroup = new()
            {
                Name = $"Filter_{location}_{shortHerdName}"
            };
            Structure.AddChild(herdGroup);

            herdGroup.Structure.AddChild(new FilterByProperty()
            {
                PropertyOfIndividual = "Location",
                Operator = System.Linq.Expressions.ExpressionType.Equal,
                Value = location,
                Parent = herdGroup,
                Name = "GrazeLocation"
            });
            herdGroup.Structure.AddChild(new FilterByProperty()
            {
                PropertyOfIndividual = "HerdName",
                Operator = System.Linq.Expressions.ExpressionType.Equal,
                Value = shortHerdName,
                Parent = herdGroup,
                Name = "GrazeHerd"
            });

            Links links = new();
            links.Resolve(herdGroup as IModel, true, recurse: false);
            // commencing event needed to wire up filter group
            var events = new Events(herdGroup);
            events.PublishToModelAndChildren("Commencing", [herdGroup, new EventArgs()]);
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            GrazeFoodStoreModel = Resources.FindResourceType<GrazeFoodStore, IGrazeFoodStoreType>(this, GrazeFoodStoreTypeName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);
            apsimLink = GrazeFoodStoreModel as GrazeFoodStoreAPSIMLink;

            RuminantTypeModel = Resources.FindResourceType<RuminantHerd, RuminantType>(this, RuminantTypeName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);

            shortfallReportingCutoff = Structure.Find<ReportResourceShortfalls>()?.PropPastureShortfallOfDesiredIntake ?? 0.02;

            HerdResource = Structure.Find<RuminantHerd>();

            AddHerdLocationFilter();

            InitialiseHerd(true, false);

            isStandAloneModel = Structure.FindParent<RuminantActivityGrazePasture>() is null;
        }

        /// <summary>An event handler responding to <c>CLEMStartOfTimeStep</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMStartOfTimeStep")]
        private void OnStartOfTimeStep(object sender, EventArgs e)
        {
            ResourceRequestList.Clear();

            pastureRequest = new ResourceRequest()
            {
                AllowTransmutation = false,
                Resource = GrazeFoodStoreModel,
                ResourceType = typeof(GrazeFoodStore),
                ResourceTypeName = GrazeFoodStoreModel.Name,
                ActivityModel = this,
                AdditionalDetails = DigestiblePasturePoolGroups,
                Category = "Grazed",
                RelatesToResource = PredictedHerdNameToDisplay,
                TransactionPending = true
            };


            //TODO: add local hoursGrazed that is reset to user level each time step but can be reduced by other activities such as RuminantActivityMove, or ManageRuminants
            // this actually needs to be a property of each individual as we don't know the how management of an individual affects grazing time.
            // grazing competition should probably favour individuals with the lowest grazing time. maybe. 

            PotentialIntakeGrazingTimeLimiter = HoursGrazed / 8;
            PotentialIntakePastureBiomassLimiter = 1.0;
            PotentialIntakeShortfallLimiter = 1.0;
            PotentialIntakePastureQualityLimiter = 1.0;
            DailyPastureRequired = 0;
            DailyPastureDesired = 0;
            Status = ActivityStatus.NotNeeded;
        }

        /// <summary>
        /// Provides provide the current resources requested.
        /// </summary>
        /// <returns>The resulting value.</returns>
        public List<ResourceRequest> RequestDetermineResources()
        {
            return RequestResourcesForTimestep();
        }

        /// <summary>
        /// Determines total herd daily pasture required and initialise intake tracking arrays.
        /// </summary>
        /// <returns>The resulting value.</returns>
        public double CalculateDailyFeedRequirement()
        {
            herdToFeed = [.. GetIndividuals<Ruminant>(GetRuminantHerdSelectionStyle.AllOnFarm)];
            currentHerdSize = herdToFeed.Count;
            if (herdToFeed.Count == 0)
            {
                return 0;
            }

            // CLEM concept not included in APSIM-AusFarm - reduce intake when pasture biomass becomes low to account for greater search time
            PotentialIntakePastureBiomassLimiter = 1 - Math.Round(Math.Exp(-RuminantTypeModel.Parameters.Grazing.IntakeCoefficientBiomass * GrazeFoodStoreModel.TonnesPerHectareStartOfTimeStep * 1000), 5);

            // calculate green limit for the breed
            double green = DigestiblePasturePoolGroups.Where(a => a.ProportionGreen == 1).Sum(a =>
            {
                static double selector(IGrazeIntakePool p) => p.AmountAvailable;
                return a.Pools.Sum(selector);
            });
            double proportionGreen = green / DigestiblePasturePoolGroups.Sum(a =>
            {
                static double selector(IGrazeIntakePool p) => p.AmountAvailable;
                return a.Pools.Sum(selector);
            });

            PotentialIntakeProportionGreenLimit = 1;
            if (proportionGreen < 0.9)
            {
                PotentialIntakeProportionGreenLimit = Math.Max(0.0, (RuminantTypeModel.Parameters.Grazing.GreenDietMax * 100) * (1 - Math.Exp(-RuminantTypeModel.Parameters.Grazing.GreenDietCoefficient * ((proportionGreen * 100) - (RuminantTypeModel.Parameters.Grazing.GreenDietZero * 100))))) / 100.0;
            }

            indRelativeDailyIntake = new double[currentHerdSize, DigestiblePasturePoolGroups.Count];
            indDailyIntakeRemaining = new double[currentHerdSize];
            indDailyGreenIntakeRemaining = new double[currentHerdSize];
            for (int i = 0; i < currentHerdSize; i++)
            {
                // required is the smallest of time and low biomass-limited potential intake (expected) and the remaining intake needed for the individual
                // it is not the remaining intake that is adjusted by the PastureBiomassLimiter but the potential, otherwise we 
                indDailyIntakeRemaining[i] = Math.Min(herdToFeed[i].Intake.SolidsDaily.Expected * PotentialIntakeGrazingTimeLimiter * PotentialIntakePastureBiomassLimiter, herdToFeed[i].Intake.SolidsDaily.Required) ;
                DailyPastureDesired += herdToFeed[i].Intake.SolidsDaily.Expected * PotentialIntakeGrazingTimeLimiter * PotentialIntakePastureBiomassLimiter;
                DailyPastureRequired += indDailyIntakeRemaining[i];
                indDailyGreenIntakeRemaining[i] = indDailyIntakeRemaining[i] * PotentialIntakeProportionGreenLimit;
            }
            currentHerdDemand = DailyPastureRequired;
            return DailyPastureRequired;
        }

        /// <summary>
        /// Determines relative intake as proportion of the individuals demand and current herd demand including green
        /// pasture limitations.
        /// </summary>
        /// <param name="group">Pasture pool group to consume.</param>
        /// <param name="groupIndex">0 Based index of the PoolGroup in list.</param>
        /// <param name="imposeGreenLimit">Switch to determine if green limits are imposed.</param>
        /// <returns>The resulting value.</returns>
        public double PrepareTakeFromGrazingPoolGroup(FoodResourceStore group, int groupIndex, bool imposeGreenLimit = true)
        {
            double sumRelIntake = 0;
            for (int i = 0; i < currentHerdSize; i++)
            {
                double amountToEat = indDailyIntakeRemaining[i];
                if (imposeGreenLimit && group.ProportionGreen > 0.9 && PotentialIntakeProportionGreenLimit < 1.0) // must be considered green pool and a green limiter calculated
                {
                    amountToEat = Math.Min(indDailyGreenIntakeRemaining[i], amountToEat);
                }
                indRelativeDailyIntake[i, groupIndex] = amountToEat/currentHerdDemand;
                sumRelIntake += indRelativeDailyIntake[i, groupIndex];
            }
            return sumRelIntake;
        }

        /// <summary>
        /// Determines the method to take the relative intake and considers any pasture shortfall and competition
        /// modifiers.
        /// </summary>
        /// <param name="group">Pasture pool group to consume.</param>
        /// <param name="groupIndex">0 Based index of pasture pool in list.</param>
        /// <param name="shortfallMultiplier">Intake multiplier based resulting from any pasture shortfall.</param>
        /// <param name="imposeGreenLimit">
        /// A value indicating if green limits are imposed. Must be set if greenlimit was imposed in
        /// previous prepareTakeFromGrazingPool.
        /// </param>
        public void TakeFromGrazingPoolGroup(FoodResourceStore group, int groupIndex, double shortfallMultiplier, bool imposeGreenLimit = true)
        {
            group.AssociatedResourceRequest = pastureRequest;
            DailyPastureTaken = 0;

            for (int i = 0; i < currentHerdSize; i++)
            {
                double amountToEat = currentHerdDemand * indRelativeDailyIntake[i, groupIndex] * shortfallMultiplier; // daily take
                if (imposeGreenLimit && group.ProportionGreen > 0.9 && PotentialIntakeProportionGreenLimit < 1.0)
                {
                    indDailyGreenIntakeRemaining[i] -= amountToEat;
                }

                // TODO: Any individual grazing time calculation needs to be added here rather than the assumed proportion of 8 hours for the entire herd
                var excess = herdToFeed[i].Intake.AddFeed(group, groupID: $"GrazePool_DMD{(int)group.Details.DryMatterDigestibility}", specifyAmount: amountToEat);

                amountToEat -= excess;
                indDailyIntakeRemaining[i] -= amountToEat; 
                if (excess > 0)
                {
                    throw new Exception($"Core development error: excess feed found in grazing [a={this.NameWithParent}] where this should not be possible");
                }
                DailyPastureTaken += amountToEat;
            }
            // add daily amount to details.amount and specifiy the total time step amount as pending in pools.
            group.Add(DailyPastureTaken);
        }

        /// <inheritdoc/>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            // this code performs all actions handled by the GrazePasture activity and is only used when this GrazePastureHerd activity has been provided alone 

            if (!isStandAloneModel)
                return null;

            ResourceRequestList.Clear();

            int greenAge = (events.Clock.Today.Month <= 3) ? 2 : 1;
            double totalNeededDaily = CalculateDailyFeedRequirement();

            DigestiblePasturePoolGroups ??= GrazeFoodStoreModel.GenerateIntakeGroups(events.Interval, greenAge);

            // fill all animals by calculating relative fill for each pool group 
            for (int i = 0; i < DigestiblePasturePoolGroups.Count; i++)
            {
                double totalRequestedTimestep = PrepareTakeFromGrazingPoolGroup(DigestiblePasturePoolGroups[i], i);

                totalRequestedTimestep *= totalNeededDaily * events.Interval;

                double shortfallMultiplier = RuminantActivityGrazePasture.CalculateShortfallMultiplier(DigestiblePasturePoolGroups[i].Pools.Sum(a => a.AmountAvailable), [totalRequestedTimestep]);

                TakeFromGrazingPoolGroup(DigestiblePasturePoolGroups[i], i, shortfallMultiplier);
            }
            CreateResourceRequest();
            PotentialIntakeShortfallLimiter = CalculatePotentialShortfallLimiter();

            return ResourceRequestList;
        }

        /// <summary>
        /// Provides determine the shortfall limiter based on the pasture required vs desired.
        /// </summary>
        /// <remarks>
        /// This handles all the individual FoodResourceStore biomass limits applied.
        /// </remarks>
        /// <returns>The potential shortfall limiter value.</returns>
        public double CalculatePotentialShortfallLimiter()
        {
            if (DailyPastureRequired == 0)
                return 1;
            return (DailyPastureRequired >= DailyPastureDesired) ? 1 - ((DailyPastureRequired - DailyPastureDesired) / DailyPastureRequired) : 1;
        }

        /// <inheritdoc/>
        public void CreateResourceRequest()
        {
            double eaten = DigestiblePasturePoolGroups.Sum(a => a.Details.Amount);
            if (eaten <= 0)
                return;

            pastureRequest.Required = eaten;
            pastureRequest.AdditionalDetails = DigestiblePasturePoolGroups;
            ResourceRequestList.Add(pastureRequest);
        }

        /// <inheritdoc/>
        protected override void AdjustResourcesForTimestep()
        {
        }

        /// <inheritdoc/>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            // all pools have been eaten in RequestResourcesForTimestep for CLEM graze forage.
            // nothing to do. We will also send apsim forage DMD pools to the IEnumerable<GrazeFoodStorePoolGroup> 

            // ToDo: work out where and how to update grazePaddock.TimeStepForageConsumed.Amount
        }

        /// <summary>An event handler responding to <c>CLEMPostRuminantConsumption</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMPostRuminantConsumption")]
        private void OnAfterDietQualityDetermined(object sender, EventArgs e)
        {
            if(pastureRequest is null)
            {
                apsimLink?.SimpleGrazingModel.ProvideExternalLivestockNoGrazing();
                return;
            }

            // provided has been tracked by the pending amounts in each pasture pool group
            double desiredTotal = DailyPastureDesired * events.Interval;
            double requiredTotal = DailyPastureRequired * events.Interval;

            double amountPriorToPending = MathUtilities.Round(DigestiblePasturePoolGroups.SelectMany(a => a.Pools).Sum(a => a.AmountInitialPending), 6);
            double amountPending = MathUtilities.Round(DigestiblePasturePoolGroups.SelectMany(a => a.Pools).Sum(a => a.AmountPending), 6);
            pastureRequest.Provided = Math.Min(pastureRequest.Required, amountPending);

            PotentialIntakePastureQualityLimiter = amountPending / requiredTotal;

            if(desiredTotal > 0)
                Status = ActivityStatus.Success;

            if (apsimLink is not null) 
            {
                // set the amount to take from pasture if APSIMLink
                // allow these to set values even if pasture.provided = 0 which allows animals to be on pasture with 0 consumption (no pasture) but still urinate etc.
                apsimLink.SimpleGrazingModel?.ProvideExternalLivestockConsumption(apsimLink.ConvertToPerHaPerDay(pastureRequest.Provided, events.Interval));

                // set the urine returned to pasture
                double urineN = apsimLink.ConvertToPerHaPerDay(herdToFeed.Sum(a => a.Output.NitrogenUrine), events.Interval);
                double dung = apsimLink.ConvertToPerHaPerDay(herdToFeed.Sum(a => a.Output.Manure), events.Interval);
                double dungN = apsimLink.ConvertToPerHaPerDay(herdToFeed.Sum(a => a.Output.NitrogenFaecal), events.Interval);
                int numberOfUrinations = (int)Math.Ceiling(apsimLink.ConvertToPerHaPerDay(herdToFeed.Count * 5.0 * events.Interval, events.Interval)); // how do we estimate this. this assumes 5 per individual per day

                apsimLink.SimpleGrazingModel?.ProvideExternalLivestockInputs(urineN, dungN, dung, numberOfUrinations);
            }

            // report shortfalls based on multipliers.

            double qualityShortfall = MathUtilities.RoundToZero(MathUtilities.PositiveDifference(amountPriorToPending, amountPending), GrazeFoodStoreType.PoolMassEpsilon);
            double resourceShortfall = MathUtilities.RoundToZero(MathUtilities.PositiveDifference(requiredTotal, amountPriorToPending), GrazeFoodStoreType.PoolMassEpsilon);

            if (qualityShortfall + resourceShortfall > 0)
            {
                ResourceRequest shortfallRequest = pastureRequest;
                shortfallRequest ??= new ResourceRequest()
                    {
                        Available = amountPriorToPending, // display all that was given
                        Required = desiredTotal,
                        ResourceType = typeof(GrazeFoodStore),
                        ResourceTypeName = GrazeFoodStoreModel.Name
                    };

                if (resourceShortfall >= qualityShortfall)
                {
                    Status = (pastureRequest.Provided == 0) ? ActivityStatus.Warning : ActivityStatus.Partial;
                    if (Status == ActivityStatus.Warning)
                    {
                        AddStatusMessage("No pasture");
                    }
                    // report desired to ignore the very low pasture biomass limiter that has been invoked with zero pasture.
                    shortfallRequest.Required = requiredTotal;
                    shortfallRequest.Available = amountPriorToPending;
                    shortfallRequest.ShortfallStatus = "BelowRequired";
                }
                else
                {
                    if (pastureRequest.Provided == 0)
                    {
                        AddStatusMessage("No pasture");
                        Status = ActivityStatus.Warning;
                    }
                    shortfallRequest.Available = amountPending;
                    shortfallRequest.Required = amountPriorToPending;
                    shortfallRequest.ShortfallStatus = "BelowDesired";
                }

                ActivitiesHolder.ReportActivityShortfall(new ResourceRequestEventArgs() { Request = shortfallRequest });

                // only allow the stop error if this is a shortfall in required not desired.
                if (MathUtilities.IsLessThan(Math.Round(GrazingCompetitionLimiter, 4), 1) && OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.ReportErrorAndStop)
                {
                    throw new ApsimXException(this, $"Insufficient pasture available for grazing in paddock ({GrazeFoodStoreModel.Name}) in time step index: {events.IntervalIndex} ({events.Clock.Today:dd\\MM\\yyyy})");
                }
            }
        }

        #region validation
        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (GrazeFoodStoreTypeName.Contains('.'))
            {
                ResourcesHolder resHolder = Structure.Find<ResourcesHolder>();
                if (resHolder is null || resHolder.FindResourceType<GrazeFoodStore, IGrazeFoodStoreType>(this, GrazeFoodStoreTypeName) is null)
                {
                    yield return new ValidationResult($"The location defined for grazing [r={GrazeFoodStoreTypeName}] in [a={Name}] is not found.{Environment.NewLine}Ensure [r=GrazeFoodStore] is present and the [GrazeFoodStoreType] is present", ["Location is not valid"]);
                }
            }
        }
        #endregion
    }
}


