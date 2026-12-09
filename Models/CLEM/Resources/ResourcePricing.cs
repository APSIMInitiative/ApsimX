using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    ///<summary>
    /// Represents the pricing of a resource other than labour and animals.
    ///</summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(AnimalFoodStoreType))]
    [ValidParent(ParentType = typeof(EquipmentType))]
    [ValidParent(ParentType = typeof(GrazeFoodStoreType))]
    [ValidParent(ParentType = typeof(GreenhouseGasesType))]
    [ValidParent(ParentType = typeof(HumanFoodStoreType))]
    [ValidParent(ParentType = typeof(LandType))]
    [ValidParent(ParentType = typeof(ProductStoreType))]
    [ValidParent(ParentType = typeof(ProductStoreTypeManure))]
    [ValidParent(ParentType = typeof(WaterType))]
    [Description("Defines the pricing of a resource type")]
    [Version(1, 0, 2, "Includes option to specify sale and purchase pricing")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/ResourcePricing.htm")]
    public class ResourcePricing : CLEMModel, IResourcePricing, IReportPricingChange
    {
        /// <summary>
        /// Gets or sets the number of resource units per packet.
        /// </summary>
        [Description("Size of packet")]
        [Required]
        public double PacketSize { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether buy and sell as whole packets.
        /// </summary>
        [Description("Only buy and sell whole packets")]
        [Required]
        public bool UseWholePackets { get; set; }

        /// <summary>
        /// Gets or sets the price of packet.
        /// </summary>
        [Description("Price per packet")]
        [Required]
        public double PricePerPacket { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the this price relates to a purchase, sale price, or both.
        /// </summary>
        [Description("Purchase or sale price")]
        [System.ComponentModel.DefaultValueAttribute(PurchaseOrSalePricingStyleType.Both)]
        [Required]
        public PurchaseOrSalePricingStyleType PurchaseOrSale { get; set; }

        /// <inheritdoc/>
        [JsonIgnore]
        public ResourcePriceChangeDetails LastPriceChange { get; set; }

        /// <summary>
        /// Calculates the value of an amount of resource.
        /// </summary>
        /// <param name="amount">Amount of resource to value.</param>
        /// <param name="respectUseWholePacket">
        /// A value specifying whether purchases are in whole packets.
        /// </param>
        /// <returns>The resulting value.</returns>
        public double CalculateValue(double amount, bool respectUseWholePacket = true)
        {
            if (PurchaseOrSale == PurchaseOrSalePricingStyleType.Sale)
            {
                throw new ApsimXException(this, "Cannot calculate the purchase price based on a sale pricing");
            }
            else
            {
                var packets = (amount / PacketSize);
                if (respectUseWholePacket && UseWholePackets)
                    packets = Math.Truncate(packets);

                return packets * PricePerPacket;
            }
        }

        /// <inheritdoc/>
        [JsonIgnore]
        public IResourceType Resource { get { return Structure.FindParent<IResourceType>(recurse: true); } }

        /// <inheritdoc/>
        [JsonIgnore]
        public double CurrentPrice { get { return PricePerPacket; } }

        /// <inheritdoc/>
        [JsonIgnore]
        public double PreviousPrice { get; set; }

        /// <inheritdoc/>
        public event EventHandler PriceChangeOccurred;

        /// <inheritdoc/>
        public void SetPrice(double amount, IModel model)
        {
            if (PreviousPrice == CurrentPrice && amount == CurrentPrice) { return; }

            PreviousPrice = CurrentPrice;
            PricePerPacket = amount;

            LastPriceChange ??= new ResourcePriceChangeDetails();

            LastPriceChange.ChangedBy = model;
            LastPriceChange.PriceChanged = this;

            // price change event
            OnPriceChanged(new PriceChangeEventArgs() { Details = LastPriceChange });
        }

        /// <summary>
        /// Provides price changed event.
        /// </summary>
        /// <param name="e">The e.</param>
        protected void OnPriceChanged(PriceChangeEventArgs e)
        {
            PriceChangeOccurred?.Invoke(this, e);
        }
    }
}
