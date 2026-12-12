using Models.CLEM.Extras;
using Models.CLEM.Activities;
using Models.CLEM.Groupings;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a cohort of other animal individuals.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(OtherAnimalsType))]
    [ValidParent(ParentType = typeof(OtherAnimalsActivityBuy))]
    [Description("Specifies an other animal cohort for initialisation or purchase")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Other animals/OtherAnimalsTypeCohort.htm")]
    public class OtherAnimalsTypeCohort : CLEMModel, IFilterable, ICloneable
    {
        /// <summary>
        /// A protected link to the CLEM resource holder.
        /// </summary>
        [Link(ByName = true)]
        protected ResourcesHolder Resources = null;

        /// <summary>
        /// Gets or sets the name of other animal type.
        /// </summary>
        [Description("Name of other animal type")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Name of Other Animal Type required")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { typeof(OtherAnimals) } }, VisibleCallback = "IsVisible")]
        [FilterByProperty]
        public string AnimalTypeName { get; set; }

        /// <summary>
        /// Gets or sets the unique cohort id.
        /// </summary>
        [Required]
        [FilterByProperty]
        public int ID { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the sex.
        /// </summary>
        [Description("Sex")]
        [Required]
        [FilterByProperty]
        public Sex Sex { get; set; }

        /// <summary>
        /// Gets or sets the initial age.
        /// </summary>
        [Description("Age")]
        [Units("years, months, days")]
        public AgeSpecifier AgeDetails { get; set; } = new int[] { 12, 0 };

        /// <summary>
        /// Gets or sets the starting number.
        /// </summary>
        [Description("Number")]
        [Required, GreaterThanEqualValue(0)]
        [FilterByProperty]
        public int Number { get; set; }

        /// <summary>
        /// Gets or sets the starting weight.
        /// </summary>
        [FilterByProperty]
        public double Weight { get; set; }

        /// <summary>
        /// Gets or sets the adjusted nmber.
        /// </summary>
        [JsonIgnore]
        public int AdjustedNumber { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the herd change reason applied.
        /// </summary>
        [JsonIgnore]
        public HerdChangeReason SaleFlag { get; set; }

        /// <summary>
        /// Gets or sets the other animal type associated with this cohort.
        /// </summary>
        [JsonIgnore]
        public OtherAnimalsType AnimalType { get; set; }

        /// <summary>
        /// Provides the current animal price group for this cohort.
        /// </summary>
        [JsonIgnore]
        public (AnimalPriceGroup Buy, AnimalPriceGroup Sell) CurrentPriceGroups { get; set; } = (null, null);

        /// <summary>
        /// Gets or sets a value specifying whether to identify cohorts that have already been considered in this time step.
        /// </summary>
        [JsonIgnore]
        public bool Considered { get; set; } = false;

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            if (Parent is OtherAnimalsType otherAnimal)
            {
                AnimalTypeName = otherAnimal.NameWithParent;
                AnimalType = otherAnimal;
            }
            else
                AnimalType = Resources.FindResourceType<OtherAnimals, OtherAnimalsType>(this, AnimalTypeName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);
        }

        /// <summary>An event handler responding to <c>CLEMStartOfTimeStep</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMStartOfTimeStep")]
        protected virtual void ResetAdjustedNumber(object sender, EventArgs e)
        {
            AdjustedNumber = Number;
        }

        /// <summary>
        /// Provides a value indicating whether the cohort belongs to an other animal type.
        /// </summary>
        /// <returns>True if the parent is not an <see cref="OtherAnimalsType"/>, otherwise false.</returns>
        public bool IsVisible()
        {
            return (Parent is OtherAnimalsType) == false;
        }

        #region ICloneable Members

        /// <summary>
        /// Provides clone the current object.
        /// </summary>
        /// <returns>The <see cref="object"/> value.</returns>
        public object Clone()
        {
            return this.MemberwiseClone();
        }

        #endregion

    }
}


