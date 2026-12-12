using APSIM.Numerics;
using Models.CLEM.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for a graze intake pool component used for grazing feed allocation.
    /// </summary>
    public interface IGrazeIntakePool: IFeed
    {
        /// <summary>
        /// Gets or sets the age of the pool in days.
        /// </summary>
        public int AgeInDays { get; set; }

        /// <summary>
        /// Gets or sets the age of the pool in months (rounded down).
        /// </summary>
        public int AgeInMonths { get; set; }

        /// <summary>
        /// Gets or sets the amount detached in this time step.
        /// </summary>
        public double Detached { get; set; }

        /// <summary>
        /// Gets or sets the amount consumed in this time step.
        /// </summary>
        public double Consumed { get; set; }

        /// <summary>
        /// Gets a value indicating whether growth occurred in the current time step.
        /// </summary>
        public bool IsGrowthThisTimeStep { get; }

        /// <summary>
        /// Gets the amount of growth in this time step.
        /// </summary>
        public double Growth { get; }

        /// <inheritdoc/>
        public string Name { get; set; }

        /// <summary>
        /// Gets the total amount of biomass in this pool.
        /// </summary>
        public double Amount { get; }

        /// <summary>
        /// Gets the available amount of biomass in this pool.
        /// </summary>
        public double AmountAvailable { get; }

        /// <summary>
        /// Gets the amount of biomass pending and being managed by an activity.
        /// </summary>
        public double AmountPending { get; }

        /// <summary>
        /// Gets the initial amount of biomass in this pool pending take by an activity.
        /// </summary>
        public double AmountInitialPending { get; }

        /// <summary>
        /// Resets the stores.
        /// </summary>
        public void Reset();

        /// <summary>
        /// Adds another pool with quality mixing performed.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This style is used when a pool needs to be added to a current pool.
        /// </para>
        /// <para>
        /// This occurs when no detachment and decay (values of zero) are included in the GrazeFoodStore parameters.
        /// </para>
        /// </remarks>
        /// <param name="pool">GrazeFoodStorePool to add to this pool.</param>
        public void Add(GrazeFoodStorePool pool);

        /// <summary>
        /// Removes an amount from the pool.
        /// </summary>
        /// <param name="removeAmount">Amount taken.</param>
        public void Remove(double removeAmount);

        /// <summary>
        /// Reduces the pending amount in the pool.
        /// </summary>
        /// <param name="amountReturned">Amount to reduce from pending.</param>
        /// <remarks>
        /// Total for time step.
        /// </remarks>
        public void ReducePending(double amountReturned);

        /// <summary>
        /// Sets the pending amount.
        /// </summary>
        /// <param name="amountPending">Amount to set for pending.</param>
        /// <remarks>
        /// Total for time step.
        /// </remarks>
        public void SetPending(double amountPending);

        /// <summary>
        /// Detaches a proportion of the pool.
        /// </summary>
        /// <param name="proportion">Proportion of the pool to detach.</param>
        /// <returns>
        /// The amount detached from the pool (kg).
        /// </returns>
        public double Detach(double proportion);

        /// <summary>
        /// Consumes a specified amount of the pool (cattle, fire, cut and carry), removing from the pool and adjusting
        /// pending if required.
        /// </summary>
        /// <param name="amount">Amount of the pool consumed.</param>
        /// <param name="reducePending">A value specifying whether pending should be reduced.</param>
        public void Consume(double amount, bool reducePending = true);

        /// <summary>
        /// Consumes the pending amount.
        /// </summary>
        public void ConsumePending();
    }
}
