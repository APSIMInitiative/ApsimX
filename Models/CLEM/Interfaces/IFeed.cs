using Models.Core;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for feed components that expose nutritional quality values.
    /// </summary>
    public interface IFeed
    {
        /// <summary>
        /// Gets or sets a value specifying the broad type of this feed.
        /// </summary>
        FeedType TypeOfFeed { get; set; }

        /// <summary>
        /// Gets or sets the gross energy content (MJ/kg DM).
        /// </summary>
        double GrossEnergyContent { get; set; }

        /// <summary>
        /// Gets or sets the metabolisable energy content (MJ/kg DM).
        /// </summary>
        double MetabolisableEnergyContent { get; set; }

        /// <summary>
        /// Gets or sets the Dry Matter Digestibility (%).
        /// </summary>
        [Description("Dry Matter Digestibility (%)")]
        double DryMatterDigestibility { get; set; }

        /// <summary>
        /// Gets or sets the fat content (ether extract) (%).
        /// </summary>
        [Description("Fat percent (%)")]
        double FatPercent { get; set; }

        /// <summary>
        /// Gets or sets the nitrogen content (%).
        /// </summary>
        [Description("Nitrogen percent (%)")]
        double NitrogenPercent { get; set; }

        /// <summary>
        /// Gets or sets the crude protein content (%).
        /// </summary>
        [Description("Crude protein percent (%)")]
        double CrudeProteinPercent { get; set; }

        /// <summary>
        /// Gets or sets the rumen degradable protein percentage (g/g CP * 100).
        /// </summary>
        [Description("Rumen degradable protein percent (%, g/g CP * 100)")]
        public double RumenDegradableProteinPercent { get; set; }

        /// <summary>
        /// Gets or sets the acid detergent insoluble protein content.
        /// </summary>
        public double AcidDetergentInsolubleProtein { get; set; }

        /// <summary>
        /// Gets or sets the gut fill when this feed is consumed alone (gut contents as a proportion of live weight).
        /// </summary>
        public double GutFill { get; set; }
    }
}
