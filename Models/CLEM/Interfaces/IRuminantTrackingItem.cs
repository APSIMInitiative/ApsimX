
using Models.CLEM.Resources;
using System;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for ruminant tracking items.
    /// </summary>
    public interface IRuminantTrackingItem
    {
        /// <summary>
        /// Gets the current amount.
        /// </summary>
        double Amount { get; }

        /// <summary>
        /// Gets the recent change.
        /// </summary>
        double Change { get; }

        /// <summary>
        /// Gets or sets the amount extra offered to other sources.
        /// </summary>
        double Net { get; set; }

        /// <summary>
        /// Gets the previous amount.
        /// </summary>
        double Previous { get; }

        /// <summary>
        /// Adjust the value of this tracking item with change.
        /// </summary>
        /// <param name="change">Amount to change by.</param>
        /// <param name="ind">Individual to provide age to determine dry protein.</param>
        void Adjust(double change, Ruminant ind);

        /// <summary>
        /// Reset the value of this tracking item to 0.
        /// </summary>
        void Reset();

        /// <summary>
        /// Set the value of this tracking item.
        /// </summary>
        /// <param name="amount">Amount to set.</param>
        void Set(double amount);
    }
}
