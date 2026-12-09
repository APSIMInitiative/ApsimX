using Models.CLEM.Interfaces;
using System;
using System.Collections.Generic;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a specific body store metric (protein or fat weight or energy) for a ruminant.
    /// </summary>
    public class RuminantTrackingItemBodyStore : IRuminantTrackingItem, IRuminantTrackingItemBodyStore
    {
        /// <inheritdoc/>
        public double Amount { get; protected set; }

        /// <inheritdoc/>
        public double Change { get; protected set; }

        /// <inheritdoc/>
        public double Previous { get { return Amount - Change; } }

        /// <inheritdoc/>
        public double Net { get; set; }

        /// <summary>
        /// Gets or sets the protein limited amount.
        /// </summary>
        public double ProteinLimited { get; set; }

        /// <summary>
        /// Dictionary of mobilisation pools by reason.
        /// </summary>
        protected readonly Dictionary<MobilisationReasonType, MobilisedPool> mobilisationPools = [];

        /// <inheritdoc/>
        public double MobiliseAmount(double amount, double efficiency, MobilisationReasonType destination)
        {
            var destinationPool = mobilisationPools.TryGetValue(destination, out MobilisedPool value) ? value : null;
            if (destinationPool == null)
            {
                destinationPool = new MobilisedPool();
                mobilisationPools[destination] = destinationPool;
            }
            amount = Math.Min(amount, this.Amount);
            destinationPool.Amount += amount * efficiency;
            destinationPool.Additional += amount * (1.0 - efficiency);
            return amount * efficiency;
        }

        /// <inheritdoc/>
        public double MobiliseAmountNeeded(double amount, double efficiency, MobilisationReasonType destination)
        {
            amount = Math.Min(amount / efficiency, this.Amount);
            return MobiliseAmount(amount, efficiency, destination);
        }

        /// <inheritdoc/>
        public double GetMobilisationProvidedByReason(MobilisationReasonType reason)
        {
            return mobilisationPools.TryGetValue(reason, out MobilisedPool value) ? value.Amount : 0;
        }

        /// <inheritdoc/>
        public double GetTotalMobilisedByReason(MobilisationReasonType? reason = null)
        {
            double total = 0;
            foreach (var pool in mobilisationPools)
            {
                if (!reason.HasValue || pool.Key == reason.Value)
                {
                    total += pool.Value.Amount + pool.Value.Additional;
                }
            }
            return total;
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantTrackingItemBodyStore"/> class with the specified parameters.
        /// </summary>
        public RuminantTrackingItemBodyStore(double initialAmount = 0)
        {
            Adjust(initialAmount);   
        }

        /// <summary>
        /// Adjusts this tracking item by the specified amount.
        /// </summary>
        /// <param name="ind">Individual to determine age and dry protein content.</param>
        /// <param name="change">Amount to change by.</param>
        public void Adjust(double change, Ruminant ind = null)
        {
            Change = change;
            if (Amount + change < 0)
                Change = -Amount;
            Amount += Change;
        }

        /// <summary>
        /// Sets the previous change based on the specified amount.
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

        /// <inheritdoc/>
        public void TimeStepReset()
        {
            // clear values in mobilisation pools
            foreach (var pool in mobilisationPools)
            {
                pool.Value.Reset();
            }
        }

    }

    /// <summary>
    /// Represents an amount mobilised and the extra needed for mobilisation efficiency.
    /// </summary>
    public class MobilisedPool
    {
        /// <summary>
        /// Gets or sets the amount mobilised for use elsewhere.
        /// </summary>
        public double Amount { get; set; }

        /// <summary>
        /// Gets or sets the additional mobilised amount due to mobilisation efficiency.
        /// </summary>
        public double Additional { get; set; }

        /// <summary>
        /// Resets the pool amounts to zero.
        /// </summary>
        public void Reset()
        {
            Amount = 0;
            Additional = 0;
        }
    }


}
