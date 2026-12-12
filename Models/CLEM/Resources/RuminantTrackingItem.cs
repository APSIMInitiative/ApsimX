using Models.CLEM.Interfaces;
using System;
using System.Collections.Generic;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a metric such as weight tracked for a ruminant.
    /// </summary>
    public class RuminantTrackingItem : IRuminantTrackingItem
    {
        /// <summary>
        /// Gets the current amount.
        /// </summary>
        public double Amount { get; protected set; }

        /// <summary>
        /// Gets the recent change.
        /// </summary>
        public double Change { get; protected set; }

        /// <summary>
        /// Gets the previous amount.
        /// </summary>
        public double Previous { get { return Amount - Change; } }

        /// <summary>
        /// Gets or sets the net amount showing any overall excess or shortfall.
        /// </summary>
        public double Net { get; set; }

        /// <summary>
        /// Gets or sets a protein limited amount.
        /// </summary>
        public double ProteinLimited { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantTrackingItem"/> class with the specified parameters.
        /// </summary>
        public RuminantTrackingItem(double initialAmount = 0)
        {
            Adjust(initialAmount);   
        }

        /// <summary>
        /// Adjusts this tracking item by the specified amount.
        /// </summary>
        /// <param name="ind">Individual to determine age and dry protein content.</param>
        /// <param name="change">Amount to change by (+ve or -ve).</param>
        public void Adjust(double change, Ruminant ind = null)
        {
            Change = change;
            if (Amount + change < 0)
                Change = -Amount;
            Amount += Change;
        }

        /// <summary>
        /// Sets the previous change.
        /// </summary>
        /// <param name="change">Amount of change.</param>
        public void SetPreviousChange(double change)
        {
            if (change >= 0)
                Change = Math.Min(Amount, change);
        }

        /// <summary>
        /// Sets this tracking item to the specified amount.
        /// </summary>
        /// <param name="amount">Amount to set.</param>
        public void Set(double amount)
        {
            Change = amount-Amount;
            Amount = amount;
        }

        /// <summary>
        /// Resets this tracking item to 0.
        /// </summary>
        public void Reset()
        {
            Change =  - Amount;
            Amount = 0;
            Net = 0;
        }
    }

}
