using Models.CLEM.Resources;
using System;

namespace Models.CLEM.Reporting
{
    /// <summary>
    /// Represents transaction details reported for ecological indicator calculations.
    /// </summary>
    [Serializable]
    public class EcolIndicatorsEventArgs : EventArgs
    {
        /// <summary>
        /// Gets or sets the ecological indicators details.
        /// </summary>
        public EcologicalIndicators Indicators { get; set; }
    }
}
