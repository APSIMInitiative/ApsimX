using System;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents object to manage measures that have an expected (potential) and actual (realised) value.
    /// </summary>
    /// <remarks>
    /// This is currently used to manage the expected and actual feed requirements of individual animals in the herd.
    /// </remarks>
    [Serializable]
    public class ExpectedActualContainer
    {
        /// <summary>
        /// Gets or sets the expected or potential value required.
        /// </summary>
        public double Expected { get; set; } = 0;

        /// <summary>
        /// Gets or sets the maximum expected or potential value required, before condition and lactation factors.
        /// </summary>
        public double MaximumExpected { get; set; } = 0;

        /// <summary>
        /// Gets the actual value achieved.
        /// </summary>
        public double Actual { get { return Received - Unneeded;  } }

        /// <summary>
        /// Gets or sets the amount received from feeding.
        /// </summary>
        public double Received { get; set; } = 0;

        /// <summary>
        /// Gets or sets the amount not needed by the individual based on feed quality etc.
        /// </summary>
        public double Unneeded { get; set; } = 0;

        /// <summary>
        /// Gets the get the proportion of expected achieved.
        /// </summary>
        public double ProportionAchieved { get { return (Expected == 0)?0:Actual / Expected; } }

        /// <summary>
        /// Gets the the amount still required to attain expected.
        /// </summary>
        public double Required { get { return Math.Max(0, Expected - Actual - Unneeded); } }

        /// <summary>
        /// Provides the expected or potential required over specified time period.
        /// </summary>
        /// <param name="days">The number of days.</param>
        /// <returns>Total amount expected.</returns>
        public double ExpectedForTimeStep(int days = 1)
        {
            return Expected * days;
        }

        /// <summary>
        /// Provides the amount achieved over specified time period.
        /// </summary>
        /// <param name="days">The number of days.</param>
        /// <returns>Total amount achieved.</returns>
        public double ActualForTimeStep(int days = 1)
        {
            return Actual * days;
        }

        /// <summary>
        /// Provides the amount still required over specified time period.
        /// </summary>
        /// <param name="days">The number of days.</param>
        /// <returns>Total amount required.</returns>
        public double RequiredForTimeStep(int days = 1)
        {
            return Required * days;
        }

        /// <summary>
        /// Resets tracked values.
        /// </summary>
        /// <param name="isSuckling">
        /// A value specifying if the individual is suckling and therefore not to reset Expected value provided by mother.
        /// </param>
        public void Reset(bool isSuckling = false)
        {
            if (!isSuckling)
            {
                MaximumExpected = 0;
                Expected = 0;
            }

            Received = 0;
            Unneeded = 0;
        }
    }
}
