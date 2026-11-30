using Models.Core;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Newtonsoft.Json;
using Models.Core.Attributes;
using Models.CLEM.Extras;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Performs management of a crop or rotation of crops in a specified area of the farm.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("This activity manages a crop(s) by assigning land to be used for child activities.")]
    [Version(1, 0, 1, "Beta build")]
    [Version(1, 0, 2, "Rotational cropping implemented")]
    [HelpUri(@"Content/Features/Activities/Crop/ManageCrop.htm")]
    [ModelAssociations(associatedModels: [typeof(CropActivityManageProduct)],
        associationStyles: [ModelAssociationStyle.Child])]
    public class CropActivityManageCrop: CLEMActivityBase, IValidatableObject, IPastureManager
    {
        private int currentCropIndex = 0;
        private int numberOfCrops = 0;

        /// <summary>
        /// Gets or sets the land type where the crop is to be grown.
        /// </summary>
        [Description("Land type where crop is to be grown")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new Type[] { typeof(Land) } })]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Land resource type required")]
        public string LandItemNameToUse { get; set; }

        /// <summary>
        /// Gets or sets the area of land requested.
        /// </summary>
        [Description("Area of crop")]
        [Required, GreaterThanEqualValue(0)]
        public double AreaRequested { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether unallocated land should be used for this field.
        /// </summary>
        [Description("Use unallocated land")]
        public bool UseAreaAvailable { get; set; }

        /// <summary>
        /// Gets or sets the area of land actually received and available for the crop.
        /// </summary>
        /// <remarks>
        /// This may be less than the area requested if there is insufficient land available.
        /// </remarks>
        [JsonIgnore]
        public double Area { get; set; }

        /// <summary>
        /// Gets or sets the land type associated with the crop.
        /// </summary>
        [JsonIgnore]
        public LandType LinkedLandItem { get; set; }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for any activity initialisation.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            if (LandItemNameToUse != null && LandItemNameToUse != "")
            {
                // locate Land Type resource for this forage.
                LinkedLandItem = Resources.FindResourceType<Land, LandType>(this, LandItemNameToUse, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);

                if (UseAreaAvailable)
                {
                    LinkedLandItem.TransactionOccurred += LinkedLandItem_TransactionOccurred;
                }
            }
        }

        /// <summary>
        /// An event handler responding to <c>FinalInitialise</c> for perform any final initialisation of the activity.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("FinalInitialise")]
        private void OnFinalInitialiseForCrop(object sender, EventArgs e)
        {
            // set and enable first crop in the list for rotational cropping.
            int i = 0;
            foreach (CropActivityManageProduct item in Children.OfType<CropActivityManageProduct>())
            {
                numberOfCrops = i+1;
                item.CurrentlyManaged = (i == currentCropIndex);
                if (item.CurrentlyManaged && LinkedLandItem != null)
                {
                    // get land for this crop (first crop in list)
                    // this may include a multiplier to modify the crop area planted and needed
                    AdjustLand(item);
                }
                i++;
            }

            if (Area == 0 && UseAreaAvailable)
            {
                Summary.WriteMessage(this, $"No area of [r={LinkedLandItem.NameWithParent}] has been assigned for [a={NameWithParent}] at the start of the simulation.\r\nThis is because you have selected to use unallocated land and all land is used by other activities.", MessageType.Warning);
            }
        }

        /// <summary>
        /// Performs rotation to the next crop in the list.
        /// </summary>
        public void RotateCrop()
        {
            if (numberOfCrops > 1)
            {
                currentCropIndex++;
                if (currentCropIndex >= numberOfCrops)
                {
                    currentCropIndex = 0;
                }

                int i = 0;
                foreach (CropActivityManageProduct item in Structure.FindChildren<CropActivityManageProduct>())
                {
                    item.CurrentlyManaged = (i == currentCropIndex);
                    if (item.CurrentlyManaged)
                    {
                        AdjustLand(item);
                    }

                    i++;
                }
            }
        }

        /// <summary>
        /// Performs adjustment of the area planted if the crop has an area planted multiplier.
        /// </summary>
        /// <param name="cropProduct">The crop product details to define final land area.</param>
        private void AdjustLand(CropActivityManageProduct cropProduct)
        {
            // is this using available land and not yet assigned, or not using available land
            if (Area == 0 || !UseAreaAvailable)
            {
                // is the requested land different to land currently provided
                double areaNeeded = UseAreaAvailable ? LinkedLandItem.AmountAvailable : (AreaRequested * cropProduct.PlantedMultiplier) - Area;
                if (areaNeeded != 0)
                {
                    if (areaNeeded > 0)
                    {
                        ResourceRequestList = [
                            new () {
                                Resource = LinkedLandItem,
                                AllowTransmutation = false,
                                Required = areaNeeded,
                                ResourceType = typeof(Land),
                                ResourceTypeName = LandItemNameToUse,
                                ActivityModel = this,
                                Category = TransactionCategory,
                                FilterDetails = null,
                                RelatesToResource = cropProduct.LinkedResourceItem.Name
                            }
                        ];

                        if (!UseAreaAvailable & LinkedLandItem != null)
                        {
                            CheckResources(ResourceRequestList, Guid.NewGuid());
                            TakeResources(ResourceRequestList);
                            //Now the Land has been allocated we have an Area
                            //Assign the area actually got after taking it. It might be less than AreaRequested (if partial)
                            Area += ResourceRequestList.FirstOrDefault().Provided;
                        }
                        else
                        {
                            Area += areaNeeded;
                        }
                        ResourceRequestList = [];
                    }
                    else
                    {
                        // excess land for planting can be returned to land resource
                        // careful that this doesn't get taken by a use all available elsewhere if you want it back again.
                        if (LinkedLandItem != null)
                        {
                            LinkedLandItem.AddToResource(-areaNeeded, this, cropProduct.LinkedResourceItem.Name, TransactionCategory);
                            Area += areaNeeded;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// An event handler responding to <c>Completed</c> for override the base class method to allow for clean up of
        /// event handlers.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("Completed")]
        private void OnSimulationCompleted(object sender, EventArgs e)
        {
            if (LinkedLandItem != null && UseAreaAvailable)
                LinkedLandItem.TransactionOccurred -= LinkedLandItem_TransactionOccurred;
        }

        /// <summary>
        /// Event handlerresponding to land type transactions to adjusts the area of land available for this
        /// crop when <c>UseAreaAvailable</c> is set to true.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        private void LinkedLandItem_TransactionOccurred(object sender, EventArgs e)
        {
            Area = LinkedLandItem.AmountAvailable;
        }

        /// <inheritdoc/>
        /// <param name="argument">Provides the argument value.</param>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            Status = ActivityStatus.NoTask;
            return;
        }

        #region validation

        /// <inheritdoc/>
        /// <param name="validationContext">Provides the validationContext value.</param>
        /// <returns>Provides the resulting value.</returns>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var cropProductChildren = Children.OfType<CropActivityManageProduct>();
            if (cropProductChildren.GroupBy(a => a.CropName).Select(a => a.Count()).Max() > 1)
            {
                yield return new ValidationResult($"More than one [a=CropActivityManageProduct] with the same [CropName] of were provided. Use rotation croppping, \"HarvestTag\" and different crop names to manage the same crop", ["Multiple crop product activities"]);
            }
        }
        #endregion
    }
}
