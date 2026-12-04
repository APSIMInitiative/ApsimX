using Models.CLEM.Resources;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for transmutation cost and conversion components.
    /// </summary>
    public interface ITransmute
    {
        /// <summary>
        /// Gets or sets the resource type to transmute.
        /// </summary>
        IResourceType TransmuteResourceType { get; set; }

        /// <summary>
        /// Gets or sets the resource group that supplies transmutation resources.
        /// </summary>
        ResourceBaseWithTransactions ResourceGroup { get; set; }

        /// <summary>
        /// Gets or sets the amount (B) per packet (A).
        /// </summary>
        double AmountPerPacket { get; set; }

        /// <summary>
        /// Gets or sets the name of the resource type to transmute.
        /// </summary>
        string TransmuteResourceTypeName { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the transmute style.
        /// </summary>
        TransmuteStyle TransmuteStyle { get; set; }

        /// <summary>
        /// Gets or sets the finance account used to record price-based transactions.
        /// </summary>
        string FinanceTypeForTransactionsName { get; set; }

        /// <summary>
        /// Calculate the number of packets needed based on shortfall supplied and style of Transmute.
        /// </summary>
        /// <param name="amount">The amount of shortfall resource.</param>
        /// <returns>The number of packets.</returns>
        double ShortfallPackets(double amount);

        /// <summary>
        /// Transforms the resource and returns the amount remaining in Transmute resource (B).
        /// </summary>
        /// <param name="request">The resource request defining the amount of transmute resource (B) needed.</param>
        /// <param name="shortfall">The amount the resource is in shortfall.</param>
        /// <param name="requiredByActivities">The amount of the transmute resource needed by other activities in the time step.</param>
        /// <param name="holder">Resource holder.</param>
        /// <param name="queryOnly">A value specifying whether to only perform the initial query and not take resources.</param>
        /// <returns>True if transmuting resource (B) into (A) is successful, otherwise false.</returns>
        bool DoTransmute(ResourceRequest request, double shortfall, double requiredByActivities, ResourcesHolder holder, bool queryOnly);
    }

}
