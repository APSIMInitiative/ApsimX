using Models.Core;
using Newtonsoft.Json;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for feed resource types that expose digestibility and nitrogen values.
    /// </summary>
    public interface IFeedType : IResourceType
    {
        /// <summary>
        /// Gets or sets the dry matter digestibility (%).
        /// </summary>
        [Description("Dry Matter Digestibility (%)")]
        double DMD { get; set; }

        /// <summary>
        /// Gets or sets the nitrogen content (%).
        /// </summary>
        [Description("Nitrogen (%)")]
        double Nitrogen { get; set; }

        /// <summary>
        /// Gets or sets the starting amount (kg).
        /// </summary>
        [Description("Starting Amount (kg)")]
        double StartingAmount { get; set; }
    }
}
