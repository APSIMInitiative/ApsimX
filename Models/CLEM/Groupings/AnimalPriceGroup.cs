using Models.CLEM.Extras;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Newtonsoft.Json;
using System.IO;
using Models.CLEM.Interfaces;

namespace Models.CLEM.Groupings
{
    /// <summary>
    /// Provides price details for a group of ruminants.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(AnimalPricing))]
    [Description("Define the sale and purchase price for a specified group of individuals")]
    [Version(1, 0, 1, "")]
    [Version(1, 0, 2, "Purchase and sales identifier used")]
    [HelpUri(@"Content/Features/Filters/Groups/AnimalPriceGroup.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class AnimalPriceGroup : FilterGroup<Ruminant>, IResourcePricing, IReportPricingChange
    {
        /// <summary>
        /// Gets or sets a value specifying the pricing style.
        /// </summary>
        [Description("Style of pricing")]
        [Required]
        public PricingStyleType PricingStyle { get; set; }

        /// <summary>
        /// Gets or sets the value of the individual.
        /// </summary>
        [Description("Value")]
        [Required, GreaterThanEqualValue(0)]
        public double Value { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the this is a purchase or sale price, or both.
        /// </summary>
        [Description("Purchase or sale price")]
        [System.ComponentModel.DefaultValueAttribute(PurchaseOrSalePricingStyleType.Both)]
        public PurchaseOrSalePricingStyleType PurchaseOrSale { get; set; }

        /// <summary>
        /// Determines the value of an individual ruminant.
        /// </summary>
        /// <param name="ind">The individual ruminant.</param>
        /// <returns>The calculated value for the specified ruminant.</returns>
        public double CalculateValue(object ind)
        {
            if(ind is Ruminant)
            {
                double multiplier = 1;
                switch (PricingStyle)
                {
                    case PricingStyleType.perHead:
                        break;
                    case PricingStyleType.perKg:
                        multiplier = (ind as Ruminant).Weight.Live;
                        break;
                    case PricingStyleType.perAE:
                        multiplier = (ind as Ruminant).Weight.AdultEquivalent;
                        break;
                    default:
                        break;
                }

                return Value * multiplier;
            }
            else
            {
                throw new ArgumentException("The object passed to CalculateValue in AnimalPriceGroup was not of type Ruminant");
            }
        }

        /// <inheritdoc/>
        [JsonIgnore]
        public ResourcePriceChangeDetails LastPriceChange { get; set; }

        /// <inheritdoc/>
        public IResourceType Resource { get { return Structure.FindParent<IResourceType>(recurse: true); } }

        /// <inheritdoc/>
        public event EventHandler PriceChangeOccurred;

        /// <inheritdoc/>
        public void SetPrice(double amount)
        {
            Value = amount;
        }

        /// <inheritdoc/>
        public double CurrentPrice { get { return Value; } }

        /// <inheritdoc/>
        [JsonIgnore]
        public double PreviousPrice { get; set; }


        /// <inheritdoc/>
        public void SetPrice(double amount, IModel model)
        {
            PreviousPrice = CurrentPrice;
            Value = amount;

            LastPriceChange ??= new ResourcePriceChangeDetails();
            LastPriceChange.ChangedBy = model;
            LastPriceChange.PriceChanged = this;

            // price change event
            OnPriceChanged(new PriceChangeEventArgs() { Details = LastPriceChange });
        }

        /// <summary>
        /// Raises the price changed event.
        /// </summary>
        /// <param name="e">The event data for the price change notification.</param>
        protected void OnPriceChanged(PriceChangeEventArgs e)
        {
            PriceChangeOccurred?.Invoke(this, e);
        }

    }
}
