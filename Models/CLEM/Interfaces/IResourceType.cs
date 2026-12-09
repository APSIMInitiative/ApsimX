using Models.CLEM.Resources;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for CLEM resource type components.
    /// </summary>
    public interface IResourceType
    {
        /// <summary>
        /// Adds to this resource with transaction recording and checks.
        /// </summary>
        /// <param name="resourceAmount">
        /// Object provided to add. This object provides the details to add.
        /// </param>
        /// <param name="activity">Activity requesting the resource.</param>
        /// <param name="relatesToResource">Name of another resource that this transaction relates to.</param>
        /// <param name="category">Category of the resource.</param>
        void AddToResource(object resourceAmount, CLEMModel activity, string relatesToResource, string category);

        /// <summary>
        /// Removes an amount from the existing store.
        /// </summary>
        /// <param name="request">Request to remove.</param>
        void RemoveFromResource(ResourceRequest request);

        /// <summary>
        /// Decreases the current pending amount by a specified amount.
        /// </summary>
        /// <param name="request">Associated resource request.</param>
        /// <param name="amountToReduce">Amount by which to reduce store pending amount.</param>
        public void DecreasePending(ResourceRequest request, double amountToReduce);

        /// <summary>
        /// Sets the amount to a new value.
        /// </summary>
        void Set(double newAmount);

        /// <summary>
        /// Gets the amount of resource currently available.
        /// </summary>
        double AmountAvailable { get; }

        /// <summary>
        /// Gets the total resource in store including pending amounts.
        /// </summary>
        double AmountTotal { get; }

        /// <summary>
        /// Gets the total resource currently pending.
        /// </summary>
        double AmountPending { get; }

        /// <summary>
        /// Gets or sets the amount of the last gain in this resource.
        /// </summary>
        double LastGain { get; set; }

        /// <summary>
        /// Provides the current price of this resource.
        /// </summary>
        /// <param name="priceType">A value specifying the pricing style to apply.</param>
        /// <returns>The resource pricing details.</returns>
        ResourcePricing Price(PurchaseOrSalePricingStyleType priceType);

        /// <summary>
        /// Gets the value of the resource.
        /// </summary>
        double? Value { get; }

        /// <summary>
        /// Gets the units of measure for this resource.
        /// </summary>
        string Units { get; }

        /// <summary>
        /// Gets or sets the component name.
        /// </summary>
        string Name { get; set; }
    }
}

