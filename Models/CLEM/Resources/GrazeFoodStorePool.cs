using APSIM.Numerics;
using BruTile;
using Models.CLEM.Interfaces;
using Models.PMF.Phen;
using NetTopologySuite.Mathematics;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel.Channels;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a pasture pool of given age as used by CLEM pasture.
    /// </summary>
    [Serializable]
    public class GrazeFoodStorePool : IGrazeIntakePool
    {
        /// <summary>The graze store value.</summary>
        private readonly GrazeFoodStoreType grazeStore;

        /// <inheritdoc/>
        public FeedType TypeOfFeed { get; set; } = FeedType.PastureTropical;

        /// <inheritdoc/>
        public double GrossEnergyContent { get; set; }

        /// <inheritdoc/>
        public double MetabolisableEnergyContent { get; set; }

        /// <inheritdoc/>
        public double FatPercent { get; set; }

        /// <summary>The nitrogen percent value.</summary>
        private double nitrogenPercent = 0;

        /// <inheritdoc/>
        public double NitrogenPercent
        {
            get
            {
                return nitrogenPercent;
            }
            set
            {
                nitrogenPercent = value;
                CrudeProteinPercent = nitrogenPercent * 6.25;
            }
        }

        /// <inheritdoc/>
        public double CrudeProteinPercent { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the style of providing the dry matter digestibility of pasture.
        /// </summary>
        public DryMatterDigestibilityStyle DMDStyle { get; set; }

        /// <summary>The dry matter digestibility value.</summary>
        private double dmd = 0;

        /// <inheritdoc/>
        public double DryMatterDigestibility 
        { 
            get
            {
                return dmd;
            }
            set
            {
                dmd = value;
                GutFill = grazeStore?.CalculateGutFill(dmd)??0.08; // ToDo: determine default gut fill if grazestore not provided.
            }
        }

        /// <inheritdoc/>
        private double rumenDegradableProteinPercent;

        /// <inheritdoc/>
        public double RumenDegradableProteinPercent
        {
            get
            {
                return rumenDegradableProteinPercent;
            }
            set
            {
                rumenDegradableProteinPercent = value;
                AcidDetergentInsolubleProtein = FoodResourcePacket.CalculateAcidDetergentInsolubleProtein(rumenDegradableProteinPercent, TypeOfFeed);
            }
        }

        /// <inheritdoc/>
        public double AcidDetergentInsolubleProtein { get; set; }

        /// <inheritdoc/>
        public double GutFill { get; set; }

        /// <summary>
        /// Gets or sets the age of pool in days.
        /// </summary>
        [JsonIgnore]
        public int AgeInDays { get; set; }

        /// <summary>
        /// Gets or sets the age of pool in months.
        /// </summary>
        [JsonIgnore]
        public int AgeInMonths { get; set; }

        /// <summary>
        /// Gets the date the growth was added to pool.
        /// </summary>
        [JsonIgnore]
        public DateTime GrowthDate { get; private set; } = new DateTime();

        /// <summary>
        /// Gets or sets the amount to set at start (kg).
        /// </summary>
        public double StartingAmount { get; set; }

        /// <summary>
        /// Gets or sets the amount detached in this time step (kg).
        /// </summary>
        public double Detached { get; set; }

        /// <summary>
        /// Gets or sets the amount consumed in this time step (kg).
        /// </summary>
        public double Consumed { get; set; }

        /// <summary>
        /// Gets a value indicating whether this is a growth time step.
        /// </summary>
        public bool IsGrowthThisTimeStep { get; private set; }

        /// <summary>
        /// Gets or sets the amount of growth in this time step (kg).
        /// </summary>
        public double Growth => (IsGrowthThisTimeStep) ? AmountAdded : 0;

        /// <inheritdoc/>
        public string Name { get; set; }

        /// <inheritdoc/>
        public string Units { get; private set; } = "kg";

        /// <inheritdoc/>
        public static ResourcePricing Price(PurchaseOrSalePricingStyleType _)
        {
            return null;
        }

        /// <inheritdoc/>
        public static double? Value
        {
            get { return null; }
        }

        /// <summary>The amount value.</summary>
        private double amount = 0;

        /// <summary>
        /// Gets or sets the amount added.
        /// </summary>
        public double AmountAdded { get; set; }

        /// <inheritdoc/>
        public double Amount => amount;

        /// <inheritdoc/>
        public double AmountAvailable => amount - AmountPending;

        /// <inheritdoc/>
        public double AmountPending { get; private set; } = 0;

        /// <inheritdoc/>
        public double AmountInitialPending { get; private set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="GrazeFoodStorePool"/> class with temporary pools (e.g. for
        /// grazing) where no store reference or age is required.
        /// </summary>
        /// <param name="startingAmount">Initial amount of biomass in the pool (kg).</param>
        /// <param name="store">Reference to the GrazeFoodStoreType that owns this pool.</param>
        public GrazeFoodStorePool(double startingAmount, GrazeFoodStoreType store = null)
        {
            if (store is not null)
                grazeStore = store;
            amount = startingAmount;
            AmountAdded = startingAmount;
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="GrazeFoodStorePool"/> class with the specified parameters.
        /// </summary>
        /// <param name="startingAmount">Initial amount of biomass in the pool (kg).</param>
        /// <param name="store">Reference to the GrazeFoodStoreType that owns this pool.</param>
        /// <param name="growthDate">Date the growth was added to pool.</param>
        /// <param name="currentDate">Current date of the simulation.</param>
        public GrazeFoodStorePool(double startingAmount, GrazeFoodStoreType store, DateTime growthDate, DateTime currentDate)
        {
            if (growthDate > currentDate)
                throw new ArgumentException($"Growth date {growthDate:d} cannot be after current date {currentDate:d} during initialisation pools in [{store.NameWithParent}]");

            amount = startingAmount;
            AmountAdded = startingAmount;
            grazeStore = store;

            UpdateAge(growthDate, currentDate);
        }

        /// <summary>
        /// Updates the age of the pool based on the growth date and current date. This method calculates the age in days and months and determines if this is a growth time step.
        /// </summary>
        /// <param name="growthDate">
        /// Date the growth was added to the pool (will be first day of time step in update pasture).
        /// </param>
        /// <param name="currentDate">Current date of the simulation.</param>
        public void UpdateAge(DateTime growthDate, DateTime currentDate)
        {
            GrowthDate = growthDate;
            IsGrowthThisTimeStep = growthDate == currentDate;

            AgeInDays = (int)(currentDate - GrowthDate).TotalDays;
            AgeInMonths = CalculateMonthsDifference(GrowthDate, currentDate);
        }

        /// <summary>Calculates the difference in months between two dates.</summary>
        /// <param name="startDate">The startDate.</param>
        /// <param name="endDate">The endDate.</param>
        /// <returns>Number of months.</returns>
        private static int CalculateMonthsDifference(DateTime startDate, DateTime endDate)
        {
            if (startDate > endDate)
            {
                throw new ArgumentOutOfRangeException(nameof(startDate), "The start date must be before the end date.");
            }

            endDate = endDate.AddDays(1);
            int months = (endDate.Year - startDate.Year) * 12 + endDate.Month - startDate.Month;

            if (endDate.Day < startDate.Day)
            {
                months--;
            }

            return months;
        }

        /// <summary>
        /// Resets the time step stores.
        /// </summary>
        public void Reset()
        {
            AmountAdded = 0;
            Detached = 0;
            Consumed = 0;
            AmountPending = 0;
            AmountInitialPending = 0;
        }

        /// <inheritdoc/>
        public void Initialise()
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Adds another pool arranging quality mixing. This style is used when a pool needs to be added to the current
        /// pool.
        /// </summary>
        /// <remarks>
        /// This occurs when no detachment and decay (values of zero) are included in the GrazeFoodStore parameters.
        /// </remarks>
        /// <param name="pool">GrazeFoodStorePool to add to this pool.</param>
        public void Add(GrazeFoodStorePool pool)
        {
            if (pool.Amount <= 0) return;

            // adjust DMD and N% based on incoming if needed
            if (DryMatterDigestibility != pool.DryMatterDigestibility || NitrogenPercent != pool.NitrogenPercent)
            {
                //amount weighted average
                DryMatterDigestibility = ((DryMatterDigestibility * Amount) + (pool.DryMatterDigestibility * pool.Amount)) / (Amount + pool.Amount);
                NitrogenPercent = ((NitrogenPercent * Amount) + (pool.NitrogenPercent * pool.Amount)) / (Amount + pool.Amount);
            }
            amount += pool.Amount;
            AmountAdded += pool.Amount;
        }

        /// <summary>
        /// Removes an amount from the pool.
        /// </summary>
        /// <param name="removeAmount">Amount taken.</param>
        public void Remove(double removeAmount)
        {
            // TODO: do when need to consider burning separate to grazing in reporting or is it all consumed
            removeAmount = Math.Min(removeAmount, Amount);
            Consumed += removeAmount;
            amount -= removeAmount;
        }

        /// <summary>
        /// Reduces the pending amount in the pool.
        /// </summary>
        /// <param name="amountReturned">Amount to reduce from pending (total for time step).</param>
        public void ReducePending(double amountReturned)
        {
            AmountPending -= Math.Min(AmountPending, amountReturned);
        }

        /// <summary>
        /// Detaches a proportion of the pool.
        /// </summary>
        /// <param name="proportion">Proportion of the pool to detach.</param>
        /// <returns>
        /// The amount detached from the pool (kg).
        /// </returns>
        public double Detach(double proportion)
        {
            double removeAmount = AmountAvailable * proportion;
            // TODO: does pending also detach? AmountPending *= proportion;
            Detached += removeAmount;
            amount -= removeAmount;
            return removeAmount;
        }

        /// <summary>
        /// Consumes a specified amount of the pool (cattle, fire, cut and carry) removing from the pool and adjusting pending if required.
        /// </summary>
        /// <param name="amount">Amount of the pool consumed.</param>
        /// <param name="reducePending">Reduce pending.</param>
        public void Consume(double amount, bool reducePending = true)
        {
            double removeAmount = Math.Min(amount, Amount);
            if (reducePending)
            {
                AmountPending = Math.Max(0, MathUtilities.RoundToZero(AmountPending - removeAmount, 1e-5));
            }
            Consumed += removeAmount;
            this.amount -= removeAmount;
        }

        /// <summary>
        /// Consumes the pending amount.
        /// </summary>
        public void ConsumePending()
        {
            Consumed += AmountPending;
            this.amount -= AmountPending;
            AmountPending = 0;
            AmountInitialPending = 0;
        }

        /// <inheritdoc/>
        public void SetPending(double amountPending)
        {
            AmountPending = amountPending;
            AmountInitialPending = amountPending;
        }

        /// <summary>
        /// Sets the amount in the pool at the start of simulation.
        /// </summary>
        /// <param name="amount">The amount to set.</param>
        public void InitialBiomassSet(double amount)
        {
            this.amount = amount;
            AmountAdded = amount;

        }
    }
}
