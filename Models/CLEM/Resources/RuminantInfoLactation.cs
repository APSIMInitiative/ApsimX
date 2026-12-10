using APSIM.Numerics;
using System;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the female ruminant lactation details.
    /// </summary>
    [Serializable]
    public class RuminantInfoLactation
    {
        /// <summary>
        /// Gets or sets the potential rate (MJ/day).
        /// </summary>
        public double PotentialRate { get; set; }

        /// <summary>
        /// Gets or sets the production rate (MJ/day).
        /// </summary>
        public double ProductionRate { get; set; }

        /// <summary>
        /// Gets or sets the production rate from the previous time step (MJ/day).
        /// </summary>
        public double ProductionRatePrevious { get; set; }

        /// <summary>
        /// Gets or sets the energy available for lactation previous time step (MJ/day).
        /// </summary>
        public double EnergyForLactationPrevious { get; set; }

        /// <summary>
        /// Gets or sets the maximum production rate (MJ/day).
        /// </summary>
        public double MaximumRate { get; set; }

        /// <summary>
        /// Gets or sets the amount produced (kg).
        /// </summary>
        [FilterByProperty]
        public double Produced { get; set; }

        /// <summary>
        /// Gets or sets the amount currently available (kg).
        /// </summary>
        [FilterByProperty]
        public double Available { get; set; }

        /// <summary>
        /// Gets or sets the amount milked (kg).
        /// </summary>
        [FilterByProperty]
        public double Milked { get; set; }

        /// <summary>
        /// Gets or sets the amount suckled (kg).
        /// </summary>
        [FilterByProperty]
        public double Suckled { get; set; }

        /// <summary>
        /// Gets or sets the energy content of the milk produced (MJ).
        /// </summary>
        public double EnergyContent { get; set; }

        /// <summary>
        /// Gets or sets the lag term for milk production.
        /// </summary>
        public double Lag { get; set; }

        /// <summary>
        /// Gets or sets the nutrition after peak lactation factor for milk production.
        /// </summary>
        public double NutritionAfterPeakLactationFactor { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether milking has been performed on individual to increase milk production.
        /// </summary>
        public bool MilkingPerformed { get; set; } = false;

        /// <summary>
        /// Removes milk from the female.
        /// </summary>
        /// <param name="amount">Amount to take.</param>
        /// <param name="reason">A value specifying the reason for taking milk.</param>
        public void Take(double amount, MilkUseReason reason)
        {
            amount = Math.Min(amount, Available);
            Available -= amount;
            switch (reason)
            {
                case MilkUseReason.Suckling:
                    Suckled += amount;
                    break;
                case MilkUseReason.Milked:
                    Milked += amount;
                    break;
                default:
                    throw new ApplicationException($"Unknown MilkUseReason [{reason}] in TakeMilk method of [r=RuminantFemale]");
            }
        }

        /// <summary>
        /// Resets milk stores.
        /// </summary>
        public void Reset()
        {
            PotentialRate = 0;
            ProductionRate = 0;
            ProductionRatePrevious = 0;
            Produced = 0;
            Available = 0;
            Milked = 0;
            Suckled = 0;
            EnergyForLactationPrevious = 0;
        }
    }
}
