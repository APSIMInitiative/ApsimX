using Models.Core;
using Models.CLEM.Limiters;
using Models.CLEM.Resources;
using Models.CLEM.Interfaces;
using Models.CLEM.Extras;
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations;
using Models.Core.Attributes;
using System.IO;
using APSIM.Numerics;

namespace Models.CLEM.Activities
{
    /// <summary>Represents performs the collection of manure from a specified paddock.</summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Undertake the collection of manure from a specified paddock in the simulation.")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Activities/Manure/CollectManurePaddock.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class ManureActivityCollectPaddock: CLEMActivityBase, IHandlesActivityCompanionModels
    {
        /// <summary>Represents the <c>clock</c> value.</summary>
        [Link]
        private readonly IClock clock = null;
        
        /// <summary>Cached value used for manure store.</summary>
        private ProductStoreTypeManure manureStore;
        
        /// <summary>Cached value used for limiter.</summary>
        private ActivityCarryLimiter limiter;
        
        /// <summary>Current amount to do value.</summary>
        private double amountToDo;
        
        /// <summary>Current amount to skip value.</summary>
        private double amountToSkip;

        /// <summary>
        /// Gets or sets the name of paddock or pasture (<c>GrazeFoodStoreType</c>) to collect from.
        /// </summary>
        [Description("Name of paddock (GrazeFoodStoreType) to collect from (blank is yards)")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { "Not specified - general yards", typeof(GrazeFoodStore) } })]
        [Required]
        public string GrazeFoodStoreTypeName { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="ManureActivityCollectPaddock"/> class with the specified parameters.
        /// </summary>
        public ManureActivityCollectPaddock()
        {
            AllocationStyle = ResourceAllocationStyle.Manual;
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            manureStore = Resources.FindResourceType<ProductStore, ProductStoreTypeManure>(this, "Manure", OnMissingResourceActionTypes.Ignore, OnMissingResourceActionTypes.ReportErrorAndStop);
            limiter = ActivityCarryLimiter.Locate(this, Structure);
        }

        /// <inheritdoc/>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "ActivityFee" or "LabourRequirement" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: [
                                            "fixed",
                                            "per kg collected",
                                        ]
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }

        /// <summary>An event handler responding to <c>CLEMCollectManure</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMCollectManure")]
        private void OnCLEMCollectManure(object sender, EventArgs e)
        {
            ManageActivityResourcesAndTasks();
        }

        /// <inheritdoc/>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            amountToSkip = 0;

            amountToDo = manureStore?.UncollectedStores.Where(a => a.Name == manureStore.Name).Sum(a =>
            {
                static double getPoolWeight(ManurePool b) => b.WetWeight;
                return a.Pools.Sum(getPoolWeight);
            }) ?? 0;

            // reduce amount by limiter if present.
            if (limiter != null)
            {
                double canBeCarried = limiter.GetAmountAvailable(clock.Today.Month);
                Status = ActivityStatus.Warning;
                AddStatusMessage("CutCarry limit enforced");
                amountToDo = Math.Max(amountToDo, canBeCarried);
            }

            // provide updated measure for companion models
            foreach (var valueToSupply in valuesForCompanionModels)
            {
                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.unit switch
                {
                    "fixed" => 1,
                    "per kg collected" => amountToDo,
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
                var tagsShort = shortfalls.FirstOrDefault();
                amountToSkip = Convert.ToInt32(amountToDo * (1 - tagsShort.Available / tagsShort.Required));
                if (amountToSkip < 0)
                {
                    Status = ActivityStatus.Warning;
                    AddStatusMessage("Resource shortfall prevented any action");
                }
            }
        }

        /// <inheritdoc/>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            double amountTaken = 0;
            if (amountToDo > 0)
            {
                if (manureStore != null)
                {
                    foreach (ManureStoreUncollected msu in manureStore.UncollectedStores.Where(a => a.Name == manureStore.Name))
                    {
                        double propCollected = 1;
                        double uncollected = msu.Pools.Sum(a => a.WetWeight);
                        if (MathUtilities.IsGreaterThanOrEqual(amountTaken + uncollected, amountToDo - amountToSkip))
                        {
                            propCollected = Math.Max(0, (amountToDo - amountToSkip) - amountTaken) / uncollected;
                        }
                        manureStore.Collect(manureStore.Name, propCollected, this);
                    }
                }
                limiter.AddWeightCarried(amountToDo - amountToSkip);
            }
            SetStatusSuccessOrPartial(amountToSkip > 0);
        }
    }
}


