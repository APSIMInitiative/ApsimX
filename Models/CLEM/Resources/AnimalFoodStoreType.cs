using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.ServiceModel.Channels;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a food resource type available to feed animals.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(AnimalFoodStore))]
    [Description("This resource represents an animal food store (e.g. lucerne)")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/AnimalFoodStore/AnimalFoodStoreType.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class AnimalFoodStoreType : CLEMResourceTypeBase, IResourceWithTransactionType, IFeed, IResourceType, IValidatableObject
    {
        /// <summary>Represents the validation member name for <see cref="UserNitrogenPercent"/>.</summary>
        private static readonly string[] memberNamesN = ["UserNitrogenPercent"];
        
        /// <summary>Represents the validation member name for <see cref="UserCrudeProteinPercent"/>.</summary>
        private static readonly string[] memberNamesCP = ["UserCrudeProteinPercent"];

        /// <inheritdoc/>
        public string Units { get; private set; } = "kg";

        /// <inheritdoc/>
        [Required]
        [Description("Broad type of feed")]
        public FeedType TypeOfFeed { get; set; }

        /// <inheritdoc/>
        [Required, GreaterThanValue(0)]
        [Description("Gross energy content")]
        [Units("MJ/kg DM")]
        public double GrossEnergyContent { get; set; } = 18.4;

        /// <inheritdoc/>
        [Required, GreaterThanValue(0)]
        [Description("Metabolisable energy content")]
        [Units("MJ/kg DM")]
        public double MetabolisableEnergyContent { get; set; }

        /// <inheritdoc/>
        [Description("Fat percent (ether extract)")]
        [Required, Percentage, GreaterThanEqualValue(0)]
        [Units("%")]
        public double FatPercent { get; set; }

        /// <inheritdoc/>
        [Description("Dry Matter Digestibility")]
        [Required, Percentage, GreaterThanEqualValue(1)]
        [Units("%")]
        public double DryMatterDigestibility { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the style used to provide crude protein content.
        /// </summary>
        [Description("Style of providing crude protein")]
        [Required]
        public CrudeProteinContentStyle CPContentStyle { get; set; } = CrudeProteinContentStyle.SpecifyCrudeProteinContent;

        /// <inheritdoc/>
        [Description("Nitrogen percent"),]
        [Core.Display(VisibleCallback = "NitrogenPropertiesVisible")]
        [Required, Percentage, GreaterThanEqualValue(0)]
        [Units("%")]
        public double UserNitrogenPercent { get; set; }

        /// <summary>
        /// Gets or sets the user-specified crude protein content (%).
        /// </summary>
        [Description("Crude protein percent")]
        [Core.Display(VisibleCallback = "CrudeProteinPropertiesVisible")]
        [Required, GreaterThanEqualValue(0)]
        [Units("%")]
        public double UserCrudeProteinPercent { get; set; }

        /// <summary>
        /// Gets or sets the gut fill proportion.
        /// </summary>
        [Description("Gut fill")]
        [Required, Proportion, GreaterThanEqualValue(0)]
        public double GutFill { get; set; } = 0.08;

        /// <summary>
        /// Gets or sets the crude protein content (%).
        /// </summary>
        public double CrudeProteinPercent { get; set; }

        /// <summary>
        /// Gets or sets the nitrogen content (%).
        /// </summary>
        public double NitrogenPercent { get; set; }

        /// <summary>Calculated rumen degradable protein percent.</summary>
        private double rumenDegradableProteinPercent;

        /// <inheritdoc/>
        [Required, Percentage, GreaterThanEqualValue(0)]
        [Description("Rumen degradable protein percent (%, g/g CP * 100)")]
        [Units("%")]
        public double RumenDegradableProteinPercent
        {
            get
            {
                return rumenDegradableProteinPercent;
            }
            set
            {
                rumenDegradableProteinPercent = value;
                AcidDetergentInsolubleProtein = FoodResourcePacket.CalculateAcidDetergentInsolubleProtein(rumenDegradableProteinPercent, TypeOfFeed);
            }
        }

        /// <inheritdoc/>
        public double AcidDetergentInsolubleProtein { get; set; }

        /// <summary>
        /// Gets or sets the starting amount (kg).
        /// </summary>
        [Description("Starting Amount (kg)")]
        [Required, GreaterThanEqualValue(0)]
        [Units("kg")]
        public double StartingAmount { get; set; }

        /// <summary>
        /// Gets or sets a packet that provides the current food quality to activities.
        /// </summary>
        [JsonIgnore]
        public FoodResourcePacket CurrentStoreDetails { get; set; }

        /// <summary>
        /// Gets or sets a packet that stores the quality details of this food.
        /// </summary>
        [JsonIgnore]
        public FoodResourcePacket StoreDetails { get; set; }

        /// <summary>
        /// Determines whether crude protein properties are visible based on crude protein content style.
        /// </summary>
        /// <returns>True if crude protein content properties should be displayed, otherwise false.</returns>
        public bool CrudeProteinPropertiesVisible()
        {
            return CPContentStyle == CrudeProteinContentStyle.SpecifyCrudeProteinContent;
        }

        /// <summary>
        /// Determines whether nitrogen properties are visible based on crude protein content style.
        /// </summary>
        /// <returns>True if nitrogen properties should be displayed, otherwise false.</returns>
        public bool NitrogenPropertiesVisible()
        {
            return (CrudeProteinPropertiesVisible() == false);
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            if (CPContentStyle == CrudeProteinContentStyle.EstimateFromNitrogenContent)
            {
                NitrogenPercent = UserNitrogenPercent;
                CrudeProteinPercent = UserNitrogenPercent * FoodResourcePacket.FeedProteinToNitrogenFactor;
            }
            else
            {
                NitrogenPercent = UserCrudeProteinPercent / FoodResourcePacket.FeedProteinToNitrogenFactor;
                CrudeProteinPercent = UserCrudeProteinPercent;
            }

            AcidDetergentInsolubleProtein = FoodResourcePacket.CalculateAcidDetergentInsolubleProtein(RumenDegradableProteinPercent, TypeOfFeed);

            // initialise the current state and details of this store
            CurrentStoreDetails = new FoodResourcePacket(this);
            StoreDetails = new FoodResourcePacket(this);

            if (StartingAmount > 0)
                AddToResource(StartingAmount, null, null, "Starting value");
        }

        #region Transactions

        /// <summary>
        /// Adds resource to the food store.
        /// </summary>
        /// <param name="resourceAmount">Specifies the object to add. This can be a <see cref="double"/> or a <see cref="FoodResourcePacket"/> containing additional feed information.</param>
        /// <param name="activity">Specifies the activity adding the resource.</param>
        /// <param name="relatesToResource">Name of another resource that this transaction relates to.</param>
        /// <param name="category">Specifies the transaction category.</param>
        public new void AddToResource(object resourceAmount, CLEMModel activity, string relatesToResource, string category)
        {
            FoodResourcePacket foodPacket;
            double addAmount;
            switch (resourceAmount.GetType().ToString())
            {
                case "System.Double":
                    foodPacket = StoreDetails;
                    addAmount = (double)resourceAmount;
                    break;
                case "Models.CLEM.Resources.FoodResourcePacket":
                    foodPacket = resourceAmount as FoodResourcePacket;
                    addAmount = foodPacket.Amount;
                    break;
                default:
                    throw new Exception($"ResourceAmount object of type {resourceAmount.GetType()} is not supported Add method in {this.Name}");
            }

            if (addAmount > 0)
            {
                // update quality details to allow mixed feed inputs
                CurrentStoreDetails.NitrogenPercent = ((CurrentStoreDetails.NitrogenPercent * AmountAvailable) + (foodPacket.NitrogenPercent * addAmount)) / (AmountTotal + addAmount);
                CurrentStoreDetails.DryMatterDigestibility = ((CurrentStoreDetails.DryMatterDigestibility * AmountAvailable) + (foodPacket.DryMatterDigestibility * addAmount)) / (AmountTotal + addAmount);
                CurrentStoreDetails.FatPercent = ((CurrentStoreDetails.FatPercent * AmountAvailable) + (foodPacket.FatPercent * addAmount)) / (AmountTotal + addAmount);
                CurrentStoreDetails.MetabolisableEnergyContent = ((CurrentStoreDetails.MetabolisableEnergyContent * AmountAvailable) + (foodPacket.MetabolisableEnergyContent * addAmount)) / (AmountTotal + addAmount);

                base.Add(addAmount);

                ReportTransaction(TransactionType.Gain, addAmount, activity, relatesToResource, category, this);
            }
        }

        #endregion

        #region validation

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (CPContentStyle == CrudeProteinContentStyle.EstimateFromNitrogenContent)
            {
                if (UserNitrogenPercent <= 0)
                {
                    yield return new ValidationResult($"Percent nitrogen content must be supplied for [r={NameWithParent}] when using [{CPContentStyle}]", memberNamesN);
                }
            }
            else if (CPContentStyle == CrudeProteinContentStyle.SpecifyCrudeProteinContent)
            {
                if (UserCrudeProteinPercent <= 0)
                {
                    yield return new ValidationResult($"Percent crude protein content must be supplied for [r={NameWithParent}] when using [{CPContentStyle}]", memberNamesCP);
                }
            }

            // ToDo: add warnings for questionable gut fill to feed type settings.

        }

        #endregion

    }
}


