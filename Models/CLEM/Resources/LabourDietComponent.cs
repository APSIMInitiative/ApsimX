using System.Collections.Generic;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a dietary component for people.
    /// </summary>
    public class LabourDietComponent
    {
        /// <summary>
        /// Gets or sets the link to the food store consumed.
        /// </summary>
        public HumanFoodStoreType FoodStore { get; set; }

        /// <summary>
        /// Gets or sets the amount consumed.
        /// </summary>
        public double AmountConsumed { get; set; }

        /// <summary>Provides other metric values.</summary>
        private readonly Dictionary<string, double> otherMetricAmounts = [];

        /// <summary>
        /// Provides add addition amount at the start of the time step to represent an amount obtained for sources other
        /// than the food store on farm.
        /// </summary>
        /// <param name="metric">Name of the metric.</param>
        /// <param name="amount">Amount provided.</param>
        public void AddOtherSource(string metric, double amount)
        {
            if (otherMetricAmounts.TryGetValue(metric, out double val))
            {
                otherMetricAmounts[metric] = val + amount;
            }
            else
            {
                otherMetricAmounts.Add(metric, amount);
            }
        }

        /// <summary>
        /// Provides the total of the specified metric in the diet.
        /// </summary>
        /// <param name="metric">The metric.</param>
        /// <returns>The amount in the diet.</returns>
        public double GetTotal(string metric)
        {
            double result = 0;
            if (FoodStore is null)
            {
                // check if initial value provided
                otherMetricAmounts.TryGetValue(metric, out result);
            }
            else
            {
                // convert to metric if possible
                var amount = FoodStore.ConvertTo(metric, AmountConsumed);
                if (amount != null)
                {
                    _ = double.TryParse(amount.ToString(), out result);
                }
            }
            return result;
        }
    }
}
