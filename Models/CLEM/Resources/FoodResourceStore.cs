using APSIM.Numerics;
using Azure.Core;
using BruTile.Wms;
using Docker.DotNet.Models;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Models.CLEM.Interfaces;
using Models.PMF;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Serialization;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a store for a particular animal food type that tracks <see cref="FoodResourcePacket"/> details as multiple instances are mixed in the diet.
    /// </summary>
    [Serializable]
    public class FoodResourceStore
    {
        /// <summary>
        /// Gets the number of days in time step.
        /// </summary>
        [JsonIgnore]
        public int NumberOfDaysInTimestep { get; private set; } = 1;

        /// <summary>
        /// Gets the store quality and quantity details as a <c href="FoodResourcePacket">FoodResourcePacket</c>.
        /// </summary>
        [JsonIgnore]
        public FoodResourcePacket Details { get; private set; } = new();

        /// <summary>
        /// Gets the pools available for grazing in this store.
        /// </summary>
        public List<IGrazeIntakePool> Pools { get; private set; }

        /// <summary>
        /// Gets or sets the proportion of the total biomass from each pool.
        /// </summary>
        public double[] PoolProportions { get; set; }

        /// <summary>
        /// Gets the proportion of the store that is considered green.
        /// </summary>
        public double ProportionGreen { get; private set; }

        /// <summary>
        /// Gets or sets a name to identify the store.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets the total crude protein in the store.
        /// </summary>
        public double CrudeProtein 
        {
            get
            {
                return Details.CrudeProtein;
            }
        }
        
        /// <summary>
        /// Gets the total rumen degradable crude protein in the store.
        /// </summary>
        public double DegradableCrudeProtein
        {
            get
            {
                return Details.DegradableProtein;
            }
        }

        /// <summary>
        /// Gets the total rumen undegradable crude protein in the store.
        /// </summary>
        public double UndegradableCrudeProtein { get { return CrudeProtein - DegradableCrudeProtein; } }

        /// <summary>
        /// Gets or sets the link to a <c href="ResourceRequest">ResourceRequest</c> to handle pending and returned feed from quality based reductions.
        /// </summary>
        public ResourceRequest AssociatedResourceRequest { get; set; }

        /// <summary>
        /// Gets or sets the link to another food resource store passed to an AddFeed method for ruminants so returned pending amounts can directed.
        /// </summary>
        public FoodResourceStore DefiningStore { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="FoodResourceStore"/> class with the specified parameters.
        /// </summary>
        /// <param name="foodResourcePacket">The food resource packet to initialise the resource with values.</param>
        public FoodResourceStore(FoodResourcePacket foodResourcePacket)
        {
            Details.SetPropertiesFromPacket(foodResourcePacket, foodResourcePacket.Amount);
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="FoodResourceStore"/> class with the specified parameters.
        /// </summary>
        /// <param name="foodResourcePacket">The food resource packet to initialise the resource with values.</param>
        /// <param name="amount">Amount to initialise store with.</param>
        /// <param name="request">Associated resource request for transactions.</param>
        /// <param name="daysInTimeStep">Number of days in time step.</param>
        public FoodResourceStore(FoodResourcePacket foodResourcePacket, double amount, ResourceRequest request = null, int daysInTimeStep = 1)
        {
            // used by Ruminant Feed
            Details.SetPropertiesFromPacket(foodResourcePacket, amount);
            if (request is not null)
                AssociatedResourceRequest = request;
            NumberOfDaysInTimestep = daysInTimeStep;
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="FoodResourceStore"/> class with the specified parameters.
        /// </summary>
        /// <param name="foodResourceStore">
        /// The food resource store to initialise the resource with values and pasture pools.
        /// </param>
        /// <param name="amount">Amount to initialise store with.</param>
        public FoodResourceStore(FoodResourceStore foodResourceStore, double amount)
        {
            // used by RuminantIntake
            Details.SetPropertiesFromPacket(foodResourceStore.Details, amount);

            DefiningStore = foodResourceStore;
            NumberOfDaysInTimestep = foodResourceStore.NumberOfDaysInTimestep;
            Pools = foodResourceStore.Pools;
            AssociatedResourceRequest = foodResourceStore.AssociatedResourceRequest;
            PoolProportions = foodResourceStore.PoolProportions;
            ProportionGreen = foodResourceStore.ProportionGreen;
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="FoodResourceStore"/> class with the specified parameters.
        /// </summary>
        /// <param name="pools">All Graze intake pools included.</param>
        /// <param name="greenAge">The age (months) below which considered green.</param>
        /// <param name="numberOfTimesteps">
        /// The number of timesteps to convert from daily rates to toal for intake to total.
        /// </param>
        /// <param name="name">Name to identify this store.</param>
        public FoodResourceStore(List<IGrazeIntakePool> pools, int greenAge, int numberOfTimesteps, string name = "")
        {
            // Called by graze
            NumberOfDaysInTimestep = numberOfTimesteps;
            Pools = pools;
            Name = name;
            double totalInPools = pools.Sum(p => p.AmountAvailable);
            PoolProportions = [.. pools.Select(p => totalInPools > 0 ? p.AmountAvailable / totalInPools : 0)];
            foreach (var pool in pools)
            {
                if (pool.AmountAvailable > 0)
                {
                    Details.AddAndMix(pool, pool.AmountAvailable);
                }
            }
            Details.ClearAmount();
            ProportionGreen = pools.Count == 0 ? 0 : pools.Where(p => p.AgeInMonths <= greenAge).Sum(a => a.AmountAvailable) / totalInPools;
        }

        /// <summary>
        /// Adds a FoodResourcePacket to this store and adjusts pool qualities.
        /// </summary>
        /// <param name="packet">Packet to add.</param>
        /// <param name="specifyAmount">Specify the amount to add rather than obtain from the packet.Amount.</param>
        public void Add(FoodResourcePacket packet, double? specifyAmount)
        {
            if (!specifyAmount.HasValue)
            {
                specifyAmount = packet.Amount;
            }

            Details.GrossEnergyContent = ((Details.GrossEnergyContent * Details.Amount) + (packet.GrossEnergyContent * specifyAmount.Value)) / (Details.Amount + specifyAmount.Value);
            Details.DryMatterDigestibility = ((Details.DryMatterDigestibility * Details.Amount) + (packet.DryMatterDigestibility * specifyAmount.Value)) / (Details.Amount + specifyAmount.Value);
            Details.FatPercent = ((Details.FatPercent * Details.Amount) + (packet.FatPercent * specifyAmount.Value)) / (Details.Amount + specifyAmount.Value);
            Details.NitrogenPercent = ((Details.NitrogenPercent * Details.Amount) + (packet.NitrogenPercent * specifyAmount.Value)) / (Details.Amount + specifyAmount.Value);
            Details.CrudeProteinPercent = ((Details.CrudeProteinPercent * Details.Amount) + (packet.CrudeProteinPercent * specifyAmount.Value)) / (Details.Amount + specifyAmount.Value);
            Details.MetabolisableEnergyContent = ((Details.MetabolisableEnergyContent * Details.Amount) + (packet.MEContent * specifyAmount.Value)) / (Details.Amount + specifyAmount.Value);
            Details.AcidDetergentInsolubleProtein = ((Details.AcidDetergentInsolubleProtein * Details.Amount) + (packet.AcidDetergentInsolubleProtein * specifyAmount.Value)) / (Details.Amount + specifyAmount.Value);
            Details.RumenDegradableProteinPercent = ((Details.RumenDegradableProteinPercent * Details.Amount) + (packet.RumenDegradableProteinPercent * specifyAmount.Value)) / (Details.Amount + specifyAmount.Value);
            Details.GutFill = ((Details.GutFill * Details.Amount) + (packet.GutFill * specifyAmount.Value)) / (Details.Amount + specifyAmount.Value);

            Details.AddAmount(specifyAmount.Value);
        }

        /// <summary>
        /// Provides simple add to store the total amount given the daily amount required.
        /// </summary>
        /// <param name="dailyAmount">The daily amount to add.</param>
        public void Add(double dailyAmount)
        {
            if (dailyAmount <= 0)
                return;

            dailyAmount *= NumberOfDaysInTimestep;
            Details.AddAmount(dailyAmount);
        }

        /// <summary>
        /// Reduces the store by a specified amount.
        /// </summary>
        /// <param name="dailyAmount">The daily amount to remove as pending.</param>
        public void ReturnPending(double dailyAmount)
        {
            if (dailyAmount <= 0)
                return;

            // reduce pending in graze food store
            // reduce pending in associated pools by amount and poolProportions[]
            switch(AssociatedResourceRequest?.Resource)
            {
                case IGrazeFoodStoreType grazeFoodType:
                    grazeFoodType.DecreasePendingByStore(AssociatedResourceRequest, DefiningStore, dailyAmount);
                    break;
                case AnimalFoodStoreType animalFoodType:
                    animalFoodType.DecreasePending(AssociatedResourceRequest, dailyAmount * DefiningStore.NumberOfDaysInTimestep); 
                    break;
            }
        }

        /// <summary>
        /// Provides a reduction from the pending store by a proportion.
        /// </summary>
        /// <param name="proportion">The proportion to reduce by.</param>
        /// <param name="reducePending">Whether to reduce the pending take from pools as well (default true).</param>
        /// <returns>The resulting value.</returns>

        public double ReduceByProportion(double proportion, bool reducePending = true)
        {
            proportion = Math.Min(1.0, Math.Max(proportion, 0));
            if (proportion <= 0)
                return 0;

            double amountToReduce = Details.Amount * proportion;
            if (reducePending)
            {
                ReturnPending(amountToReduce);
            }
            return amountToReduce;
        }

        /// <summary>
        /// Gets the digestibility Undegradable Protein.
        /// </summary>
        public double DUDP
        {
            get
            {
                return Details.TypeOfFeed switch
                {
                    FeedType.HaySilage or 
                    FeedType.PastureTemperate or
                    FeedType.PastureTropical => Math.Max(0.05, Math.Min(5.5 * Details.CrudeProteinPercent - 0.178, 0.85)),
                    FeedType.Concentrate => 0.9 * (1 - (MathUtilities.IsGreaterThan(Details.UndegradableCrudeProteinPercent, 0)?Details.AcidDetergentInsolubleProtein / (Details.UndegradableCrudeProteinPercent / 100.0) : 0)),
                    _ => 0,
                };
            }
        }

        /// <summary>
        /// Gets the metabolisable energy.
        /// </summary>
        public double ME 
        { 
            get 
            { 
                if (MathUtilities.IsLessThanOrEqual(Details.Amount, 0.0))
                {
                    return 0;
                }

                return Details.MEContent * Details.Amount; 
            } 
        }

        /// <summary>
        /// Gets the fermentable metabolisable energy.
        /// </summary>
        public double FME 
        { 
            get 
            {
                // Freer assumes only concentrates account for fat as all other feeds considered low fat
                // For consistency we apply both the crude protein and fat given they are provided with any feed type.
                return ME - (23.6 * UndegradableCrudeProtein) - (39.3 * (Details.FatPercent / 100) * Details.Amount);
            }
        }

        /// <summary>
        /// Gets or sets the proportion of this feed that is legume required for grazing APSIM forages.
        /// </summary>
        public double ProportionLegume { get; set; } = 0;

        /// <summary>
        /// Provides reset running stores.
        /// </summary>
        public void Reset()
        {
            Details.Reset();
        }
    }
}
