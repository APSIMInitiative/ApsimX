using Models.CLEM.Interfaces;
using Models.Core;
using System;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents details of a resource price change.
    /// </summary>
    [Serializable]
    public class ResourcePriceChangeDetails
    {
        /// <summary>
        /// Gets or sets the pricing component.
        /// </summary>
        public IResourcePricing PriceChanged { get; set; }

        /// <summary>
        /// Gets or sets the model making the change.
        /// </summary>
        public IModel ChangedBy { get; set; }
    }

    /// <summary>
    /// Represents event arguments for price change to bubble details.
    /// </summary>
    [Serializable]
    public class PriceChangeEventArgs : EventArgs
    {
        /// <summary>
        /// Gets or sets the price change details.
        /// </summary>
        public ResourcePriceChangeDetails Details { get; set; }
    }
}
