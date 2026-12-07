using System;

namespace Models.CLEM.Reporting
{
    /// <summary>
    /// Represents summary statistics of a list used with <see cref="ReportRuminantAttributeSummary"/>.
    /// </summary>
    [Serializable]
    public class ListStatistics
    {
        /// <summary>
        /// Gets or sets the average of list.
        /// </summary>
        public double Average { get; set; }

        /// <summary>
        /// Gets or sets the standard deviation.
        /// </summary>
        public double StandardDeviation { get; set; }

        /// <summary>
        /// Gets or sets the average of the mate in list.
        /// </summary>
        public double AverageMate { get; set; }

        /// <summary>
        /// Gets or sets the standard deviation.
        /// </summary>
        public double StandardDeviationMate { get; set; }

        /// <summary>
        /// Gets or sets the number of individuals with attribute.
        /// </summary>
        public int Count { get; set; }

        /// <summary>
        /// Gets or sets the total number of individuals.
        /// </summary>
        public int Total { get; set; }

        /// <summary>
        /// Gets or sets the number of individuals with Mate value.
        /// </summary>
        public int TotalMate { get; set; }

    }
}
