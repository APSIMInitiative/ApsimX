using System;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the ecological indicator metrics for a given pasture.
    /// </summary>
    [Serializable]
    public class EcologicalIndicators
    {
        /// <summary>
        /// Gets or sets the name of the resource holding these details.
        /// </summary>
        public string ResourceType { get; set; }

        /// <summary>
        /// Gets or sets the land condition index.
        /// </summary>
        public double LandConditionIndex { get; set; }

        /// <summary>
        /// Gets or sets the grass basla area.
        /// </summary>
        public double GrassBasalArea { get; set; }

        /// <summary>
        /// Gets or sets the average monthly stocking rate (Adult Equivalents/square km).
        /// </summary>
        public double StockingRate { get; set; }

        /// <summary>
        /// Gets or sets the utilisation percentage (%).
        /// </summary>
        public double Utilisation { get; set; }

        /// <summary>
        /// Gets or sets the erosion.
        /// </summary>
        public double Erosion { get; set; }

        /// <summary>
        /// Gets or sets the runoff.
        /// </summary>
        public double Runoff { get; set; }

        /// <summary>
        /// Gets or sets the rainfall.
        /// </summary>
        public double Rainfall { get; set; }

        /// <summary>
        /// Gets or sets the cover.
        /// </summary>
        public double Cover { get; set; }

        /// <summary>
        /// Gets or sets the tree basal area.
        /// </summary>
        public double TreeBasalArea { get; set; }

        /// <summary>
        /// Gets or sets the tree carbon.
        /// </summary>
        public double TreeCarbon { get; set; }

        /// <summary>
        /// Gets or sets the perennials.
        /// </summary>
        public double Perennials { get; set; }

        //methane - done elsewhere
        //soilC - need to look at this
        //Burnkg - will be in burn pasture activity
        //methaneFire - created by burn pasture activity
        //N2OOFire - created by burn pasture activity

        /// <summary>
        /// Provides reset all values.
        /// </summary>
        public void Reset()
        {
            Erosion = 0;
            Runoff = 0;
            Rainfall = 0;
            Cover = 0;
            TreeBasalArea = 0;
            TreeCarbon = 0;
            Perennials = 0;
        }
    }
}
