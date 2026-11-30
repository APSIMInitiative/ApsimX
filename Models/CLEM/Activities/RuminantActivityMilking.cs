using Models.Core;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.CLEM.Extras;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Models.Core.Attributes;
using System.IO;
using Models.CLEM.Groupings;
using APSIM.Numerics;

namespace Models.CLEM.Activities
{
    /// <summary>Performs milking of lactating individuals.</summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Perform milking of lactating breeders")]
    [Version(1, 1, 0, "Implements event based activity control")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Activities/Ruminant/RuminantMilking.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantActivityMilking: CLEMRuminantActivityBase, IHandlesActivityCompanionModels
    {
        private int numberToDo;
        private int numberToSkip;
        private double amountToDo;
        private double amountToSkip;
        private object milkStore;
        private IEnumerable<RuminantFemale> uniqueIndividuals;
        private IEnumerable<RuminantGroup> filterGroups;

        /// <summary>
        /// Gets or sets the name of the resource store where to place milk.
        /// </summary>
        [Description("Store to place milk")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { typeof(AnimalFoodStore), typeof(HumanFoodStore), typeof(ProductStore) } })]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Name of milk store required")]
        public string ResourceTypeName { get; set; }

        /// <inheritdoc/>
        /// <param name="type">Provides the type value.</param>
        /// <returns>Provides the resulting value.</returns>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "RuminantGroup" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: []
                                        ),
                "ActivityFee" or "LabourRequirement" => new LabelsForCompanionModels(
                                        identifiers: [
                                            "Number milked",
                                            "Litres milked",
                                        ],
                                        measures: [
                                            "fixed",
                                            "per head",
                                            "per L milked"
                                        ]
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantActivityMilking"/> class.
        /// </summary>
        public RuminantActivityMilking()
        {
            AllocationStyle = ResourceAllocationStyle.Manual;
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for any activity initialisation.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            this.InitialiseHerd(false, true);
            filterGroups = GetCompanionModelsByIdentifier<RuminantGroup>( false, true);

            milkStore = Resources.FindResourceType<ResourceBaseWithTransactions, IResourceType>(this, ResourceTypeName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);
        }

        /// <summary>
        /// An event handler responding to <c>CLEMAnimalMilkProduction</c> for calculation of milk producton.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMAnimalMilkProduction")]
        private void OnCLEMMilkProduction(object sender, EventArgs e)
        {
            // this method will ensure the milking status is defined for females after births when lactation is set and before milk production is determined
            foreach (RuminantFemale item in this.CurrentHerd(true).OfType<RuminantFemale>().Where(a => a.IsLactating))
            {
                // set these females to state milking performed so they switch to the non-suckling milk production curves.
                item.Milk.MilkingPerformed = true;
            }
        }

        /// <summary>
        /// An event handler responding to <c>CLEMAnimalMilking</c> for performing milking activities.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMAnimalMilking")]
        protected override void OnGetResourcesPerformActivity(object sender, EventArgs e)
        {
            ManageActivityResourcesAndTasks();
        }

        /// <inheritdoc/>
        /// <param name="argument">Provides the argument value.</param>
        /// <returns>Provides the resulting value.</returns>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            amountToSkip = 0;
            numberToDo = 0;
            numberToSkip = 0;
            IEnumerable<RuminantFemale> herd = GetIndividuals<RuminantFemale>(GetRuminantHerdSelectionStyle.AllOnFarm).Where(a => a.IsLactating);
            uniqueIndividuals = GetUniqueIndividuals<RuminantFemale>(filterGroups, herd, Structure);
            numberToDo = uniqueIndividuals?.Count() ?? 0;
            amountToDo = uniqueIndividuals.Sum(a => a.Milk.Available);

            foreach (var valueToSupply in valuesForCompanionModels)
            {
                int number = numberToDo;
                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.identifier switch
                {
                    "Number milked" => valueToSupply.Key.unit switch
                    {
                        "fixed" => 1,
                        "per head" => number,
                        _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                    },
                    "Litres milked" => valueToSupply.Key.unit switch
                    {
                        "fixed" => 1,
                        "per L milked" => (double?)amountToDo,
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
                var numberShort = shortfalls.Where(a => a.CompanionModelDetails.identifier == "Number milked").FirstOrDefault();
                if (numberShort != null)
                {
                    numberToSkip = Convert.ToInt32(numberToDo * (1 - numberShort.Available / numberShort.Required));
                    if (numberToSkip == numberToDo)
                    {
                        Status = ActivityStatus.Warning;
                        AddStatusMessage("Resource shortfall prevented any action");
                    }
                }

                var amountShort = shortfalls.Where(a => a.CompanionModelDetails.identifier == "Litres milked").FirstOrDefault();
                if (amountShort != null)
                {
                    amountToSkip = Convert.ToInt32(amountToDo * (1 - amountShort.Available / amountShort.Required));
                    if (MathUtilities.FloatsAreEqual(amountToSkip, amountToDo))
                    {
                        Status = ActivityStatus.Warning;
                        AddStatusMessage("Resource shortfall prevented any action");
                    }
                }
            }
        }

        /// <inheritdoc/>
        /// <param name="argument">Provides the argument value.</param>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            if (numberToDo - numberToSkip > 0)
            {
                amountToDo -= amountToSkip;
                double amountDone = 0;
                int number = 0;
                foreach (RuminantFemale ruminant in uniqueIndividuals.SkipLast(numberToSkip).ToList())
                {
                    amountDone += ruminant.Milk.Available;
                    amountToDo -= ruminant.Milk.Available;
                    ruminant.Milk.Take(ruminant.Milk.Available, MilkUseReason.Milked);
                    number++;
                    if (amountToDo <= 0)
                        break;
                }
                (milkStore as IResourceType).AddToResource(amountDone, this, PredictedHerdNameToDisplay, TransactionCategory);

                SetStatusSuccessOrPartial((number == numberToDo && amountToDo <= 0) == false);
            }
        }
    }
}
