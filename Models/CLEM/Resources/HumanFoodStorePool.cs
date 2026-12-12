using Newtonsoft.Json;
using System;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a human food pool of given age.
    /// </summary>
    /// <remarks>
    /// Initialises a new instance of the <see cref="HumanFoodStorePool"/> class with the specified parameters.
    /// </remarks>
    /// <param name="amount">Amount of food.</param>
    /// <param name="age">Age of food.</param>
    [Serializable]
    public class HumanFoodStorePool(double amount, int age)
    {
        /// <summary>
        /// Gets the amount (kg).
        /// </summary>
        [JsonIgnore]
        public double Amount { get { return amount; } }

        /// <summary>The amount value.</summary>
        private double amount = amount;

        /// <summary>
        /// Gets or sets the age of pool in months.
        /// </summary>
        [JsonIgnore]
        public int Age { get; set; } = age;

        #region transactions

        /// <summary>
        /// Adds a HumanFoodStorePool to this pool. This style to the store.
        /// </summary>
        /// <param name="pool">HumanFoodStorePool to add.</param>
        public void Add(HumanFoodStorePool pool)
        {
            if (pool.Amount > 0)
            {
                amount += pool.Amount;
            }
        }

        /// <summary>
        /// Adds an amount to this pool.
        /// </summary>
        /// <param name="amount">The amount to add.</param>
        public void Add(double amount)
        {
            if (amount > 0)
            {
                this.amount += amount;
            }
        }

        /// <summary>
        /// Removes an amount from this pool.
        /// </summary>
        /// <param name="removeAmount">The amount to remove.</param>
        /// <returns>The resulting value.</returns>
        public double Remove(double removeAmount)
        {
            removeAmount = Math.Min(amount, removeAmount);
            amount -= removeAmount;
            return removeAmount;
        }
        #endregion
    }
}
