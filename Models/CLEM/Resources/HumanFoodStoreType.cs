using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a human food store type.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(HumanFoodStore))]
    [Description("This resource represents a human food store (e.g. milk, eggs, wheat)")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Human food store/HumanFoodStoreType.htm")]
    public class HumanFoodStoreType : CLEMResourceTypeBase, IResourceWithTransactionType, IResourceType
    {
        /// <inheritdoc/>
        [Description("Units (nominal)")]
        public string Units { get; set; }

        /// <summary>
        /// Gets or sets the conversion from units to kg.
        /// </summary>
        [Description("kg per unit")]
        [Required, GreaterThanValue(0)]
        public double ConvertToKg { get; set; } = 1;

        /// <summary>
        /// Gets or sets the edible proportion of raw product.
        /// </summary>
        [Description("Edible proportion of raw product")]
        [Required, GreaterThanValue(0), Proportion]
        public double EdibleProportion { get; set; } = 1;

        /// <summary>
        /// Gets or sets the number of months before this food store spoils and is unfit for consumption by humans.
        /// </summary>
        [Description("Use by age (0 unlimited)")]
        [Units("months")]
        [Required, GreaterThanEqualValue(0)]
        public int UseByAge { get; set; }

        /// <summary>
        /// Gets or sets the starting Amount.
        /// </summary>
        [Description("Starting amount")]
        [Required, GreaterThanEqualValue(0)]
        public double StartingAmount { get; set; }

        /// <summary>
        /// Gets or sets the starting age of the food.
        /// </summary>
        [Description("Starting age")]
        [Units("months")]
        [Required, GreaterThanEqualValue(0)]
        public int StartingAge { get; set; }

        /// <summary>
        /// A list of pools available.
        /// </summary>
        [JsonIgnore]
        public List<HumanFoodStorePool> Pools = [];

        /// <inheritdoc/>
        [JsonIgnore]
        public new double AmountTotal => Pools.Sum(a => a.Amount);

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            if (StartingAmount > 0)
            {
                HumanFoodStorePool initialpPool = new(StartingAmount, StartingAge);
                AddToResource(initialpPool, null, null, "Starting value");
            }
        }

        /// <summary>An event handler responding to <c>Completed</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The e.</param>
        [EventSubscribe("Completed")]
        private void OnSimulationCompleted(object sender, EventArgs e)
        {
            Pools?.Clear();
            Pools = null;
        }

        /// <summary>An event handler responding to <c>CLEMAgeResources</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMAgeResources")]
        private void OnCLEMAgeResources(object sender, EventArgs e)
        {
            if (UseByAge > 0)
            {
                foreach (var pool in Pools)
                {
                    pool.Age++;
                }

                // remove all spoiled pools
                double spoiled = Pools.Where(a => a.Age >= UseByAge).Sum(a => a.Amount);
                if (spoiled > 0)
                {
                    Pools.RemoveAll(a => a.Age >= UseByAge);
                    // report spoiled loss
                    ReportTransaction(TransactionType.Loss, spoiled, this, "", "Spoiled", this);
                }
            }
        }

        #region Transactions

        /// <summary>
        /// Provides add to food store.
        /// </summary>
        /// <param name="resourceAmount">Object to add. This object can be double or contain additional information (e.g. Nitrogen) of food being added.</param>
        /// <param name="activity">Name of activity adding resource.</param>
        /// <param name="relatesToResource">Name of another resource that this transaction relates to.</param>
        /// <param name="category">The category.</param>
        public new void AddToResource(object resourceAmount, CLEMModel activity, string relatesToResource, string category)
        {
            HumanFoodStorePool pool = resourceAmount switch
            {
                HumanFoodStorePool _ => resourceAmount as HumanFoodStorePool,
                double _ => new HumanFoodStorePool((double)resourceAmount, 0),
                _ => throw new Exception($"ResourceAmount object of type [{resourceAmount.GetType().Name}] is not supported in [r={Name}]"),
            };
            if (pool.Amount > 0)
            {
                HumanFoodStorePool poolOfAge = Pools.Where(a => a.Age == pool.Age).FirstOrDefault();
                if (poolOfAge is null)
                {
                    Pools.Insert(0, pool);
                }
                else
                {
                    poolOfAge.Add(pool.Amount);
                }

                ReportTransaction(TransactionType.Gain, pool.Amount, activity, relatesToResource, category, this);
            }
        }

        /// <inheritdoc/>
        public new void RemoveFromResource(ResourceRequest request)
        {
            if (request.Required == 0)
            {
                return;
            }

            // if this request aims to trade with a market see if we need to set up details for the first time
            if (request.MarketTransactionMultiplier > 0)
            {
                FindEquivalentMarketStore();
            }

            double amountRequired = request.Required;
            foreach (HumanFoodStorePool pool in Pools.OrderByDescending(a => a.Age))
            {
                // take min of amount in pool, remaining intake needed
                double amountToRemove = Math.Min(pool.Amount, amountRequired);
                amountRequired -= amountToRemove;

                // remove resource from pool
                pool.Remove(amountToRemove);

                // send to market if needed
                if (request.MarketTransactionMultiplier > 0 && EquivalentMarketStore != null)
                {
                    (EquivalentMarketStore as HumanFoodStoreType).AddToResource(new HumanFoodStorePool(amountToRemove * request.MarketTransactionMultiplier, pool.Age), request.ActivityModel, this.NameWithParent, "Farm sales");
                }

                if (amountRequired <= 0)
                {
                    break;
                }
            }

            double amountRemoved = request.Required - amountRequired;
            if (amountRemoved > 0)
            {
                request.Provided = amountRemoved;
                ReportTransaction(TransactionType.Loss, amountRemoved, request.ActivityModel, request.RelatesToResource, request.Category, this);
            }
        }


        #endregion
    }
}




