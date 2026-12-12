using DocumentFormat.OpenXml.Office.CoverPageProps;
using Models.CLEM.Resources;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for a food resource packet component.
    /// </summary>
    public interface IFoodResourceStore
    {
        /// <summary>
        /// Gets the amount in the packet.
        /// </summary>
        double Amount { get; }

        /// <summary>
        /// Gets the feed packet details as a <c href="FoodResourcePacket">FoodResourcePacket</c>.
        /// </summary>
        public FoodResourcePacket Details { get; }
    }
}
