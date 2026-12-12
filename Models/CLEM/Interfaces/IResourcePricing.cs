using Models.CLEM.Resources;
using Models.Core;
using System;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for resource pricing components.
    /// </summary>
    public interface IResourcePricing
    {
        /// <summary>
        /// Gets or sets a value specifying the purchase or sale pricing style.
        /// </summary>
        PurchaseOrSalePricingStyleType PurchaseOrSale { get; set; }

        /// <summary>
        /// Gets or sets the previous price.
        /// </summary>
        double PreviousPrice { get; set; }

        /// <summary>
        /// Gets the current price.
        /// </summary>
        double CurrentPrice { get; }

        /// <summary>
        /// Sets the current price.
        /// </summary>
        /// <param name="amount">New price.</param>
        /// <param name="model">Modifying model.</param>
        void SetPrice(double amount, IModel model);

        /// <summary>
        /// Gets the resource.
        /// </summary>
        IResourceType Resource { get; }

        /// <summary>
        /// Gets or sets the component name.
        /// </summary>
        string Name { get; set; }

        /// <summary>
        /// Gets the full component name with parent.
        /// </summary>
        string NameWithParent { get; }
    }

    /// <summary>
    /// Defines a contract for components that report resource price changes.
    /// </summary>
    public interface IReportPricingChange
    {
        /// <summary>
        /// Price changed event handler.
        /// </summary>
        event EventHandler PriceChangeOccurred;

        /// <summary>
        /// Gets or sets the last price change details.
        /// </summary>
        ResourcePriceChangeDetails LastPriceChange { get; set; }
    }

}
