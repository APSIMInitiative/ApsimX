using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Newtonsoft.Json;
using System.IO;
using APSIM.Numerics;
using Models.CLEM.Extras;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Provides the processing of one resource into another resource.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Process one resource into another resource with associated labour and costs")]
    [HelpUri(@"Content/Features/Activities/All resources/ProcessResource.htm")]
    [Version(1, 0, 1, "")]
    public class ResourceActivityProcess : CLEMActivityBase, IHandlesActivityCompanionModels
    {
        /// <summary>Current amount to do value.</summary>
        private double amountToDo;
        
        /// <summary>Current amount to skip value.</summary>
        private double amountToSkip;
        
        /// <summary>Cached value used for resource request.</summary>
        private ResourceRequest resourceRequest;
        
        /// <summary>Cached value used for resource type process model.</summary>
        [JsonIgnore]
        private IResourceType resourceTypeProcessModel;
        
        /// <summary>Cached value used for resource type created model.</summary>
        [JsonIgnore]
        private IResourceType resourceTypeCreatedModel;

        /// <summary>
        /// Gets or sets the name of the Resource type to process.
        /// </summary>
        [Description("Resource to process")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { typeof(AnimalFoodStore), typeof(HumanFoodStore), typeof(Equipment), typeof(GreenhouseGases), typeof(OtherAnimals), typeof(ProductStore), typeof(WaterStore) } })]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Name of resource type to process required")]
        public string ResourceTypeProcessedName { get; set; }

        /// <summary>
        /// Gets or sets the name of the Resource type being created.
        /// </summary>
        [Description("Resource created")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { typeof(AnimalFoodStore), typeof(HumanFoodStore), typeof(Equipment), typeof(GreenhouseGases), typeof(OtherAnimals), typeof(ProductStore), typeof(WaterStore) } })]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Name of resource type created required")]
        public string ResourceTypeCreatedName { get; set; }

        /// <summary>
        /// Gets or sets the conversion rate from the processed resource to the created resource.
        /// </summary>
        [Description("Rate to convert processed resource to created resource")]
        [Required, GreaterThanValue(0)]
        public double ConversionRate { get; set; }

        /// <summary>
        /// Gets or sets a reserve level below which processing will not occur.
        /// </summary>
        [Description("Amount to reserve")]
        [Required, GreaterThanEqualValue(0)]
        public double Reserve { get; set; }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            resourceTypeProcessModel = Resources.FindResourceType<ResourceBaseWithTransactions, IResourceType>(this, ResourceTypeProcessedName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);
            resourceTypeCreatedModel = Resources.FindResourceType<ResourceBaseWithTransactions, IResourceType>(this, ResourceTypeCreatedName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);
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
                                            "per amount to process"
                                        ]
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }

        /// <inheritdoc/>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            List<ResourceRequest> resourcesNeeded = [];
            resourceRequest = null;

            amountToSkip = 0;
            amountToDo = resourceTypeProcessModel.AmountAvailable;
            if (MathUtilities.IsPositive(Reserve))
            {
                amountToDo = Math.Min(amountToDo, Reserve);
            }

            // provide updated measure for companion models
            foreach (var valueToSupply in valuesForCompanionModels)
            {
                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.unit switch
                {
                    "fixed" => 1,
                    "per amount to process" => amountToDo,
                    _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                };
            }

            if (MathUtilities.IsPositive(amountToDo))
            {
                resourceRequest = new ResourceRequest()
                {
                    AllowTransmutation = false,
                    Required = amountToDo,
                    Resource = resourceTypeProcessModel,
                    ResourceType = (resourceTypeProcessModel as Model).Parent.GetType(),
                    ResourceTypeName = (resourceTypeProcessModel as Model).Name,
                    ActivityModel = this,
                    Category = TransactionCategory,
                    RelatesToResource = (resourceTypeCreatedModel as CLEMModel).NameWithParent
                };
                resourcesNeeded.Add(resourceRequest);
            }
            return resourcesNeeded;
        }

        /// <inheritdoc/>
        protected override void AdjustResourcesForTimestep()
        {
            IEnumerable<ResourceRequest> shortfalls = MinimumShortfallProportion();
            if (shortfalls.Any())
            {
                var unitShort = shortfalls.FirstOrDefault();
                if (OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.SkipActivity || OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.ReportErrorAndStop)
                {
                    resourceRequest.Required = 0;
                    Status = ActivityStatus.Skipped;
                }
                else
                {
                    amountToSkip = Convert.ToInt32(amountToDo * (1 - unitShort.Available / unitShort.Required));
                    resourceRequest.Required -= amountToSkip;
                    if (unitShort.Available == 0)
                    {
                        Status = ActivityStatus.Warning;
                        AddStatusMessage("Resource shortfall prevented any action");
                    }
                }
            }
        }

        /// <inheritdoc/>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            // processed resource should already be taken if all was ok
            if (resourceRequest != null && resourceRequest.Provided > 0)
            {
                // add created resources
                resourceTypeCreatedModel.AddToResource(resourceRequest.Provided * ConversionRate, this, (resourceTypeCreatedModel as CLEMModel).NameWithParent, "Created");
                SetStatusSuccessOrPartial(amountToSkip > 0);
            }
        }
    }
}


