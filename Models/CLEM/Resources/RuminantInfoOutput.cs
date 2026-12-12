using System;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents ruminant output details.
    /// </summary>
    [Serializable]
    public class RuminantInfoOutput
    {
        /// <summary>
        /// Gets or sets the enteric methane emitted.
        /// </summary>
        public double Methane { get; set; }

        /// <summary>
        /// Gets or sets the nitrogen excreted in urine.
        /// </summary>
        public double NitrogenUrine { get; set; }

        /// <summary>
        /// Gets or sets the nitrogen excreted in faeces.
        /// </summary>
        public double NitrogenFaecal { get; set; }

        /// <summary>
        /// Gets or sets the manure produced.
        /// </summary>
        public double Manure { get; set; }

        /// <summary>
        /// Gets or sets the nitrogen balance.
        /// </summary>
        public double NitrogenBalance { get; set; }

        /// <summary>
        /// Gets the total nitrogen excreted.
        /// </summary>
        public double NitrogenExcreted { get { return NitrogenUrine + NitrogenFaecal; } }

        /// <summary>
        /// Resets all stores.
        /// </summary>
        public void Reset()
        {
            Methane = 0;
            NitrogenUrine = 0;
            NitrogenFaecal = 0;
            Manure = 0;
        }
    }
}
