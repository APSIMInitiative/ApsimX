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
    /// Represents a product store specifically for managing manure.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ProductStore))]
    [Description("This resource represents a manure store. This is a special type of Product Store Type and is needed for manure management and must be named \"Manure\".")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Products/ManureType.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class ProductStoreTypeManure : CLEMResourceTypeBase, IResourceWithTransactionType, IResourceType
    {
        /// <summary>The CLEMevents component.</summary>
        [Link(IsOptional = true)]
        private readonly CLEMEvents events = null;

        /// <summary>
        /// Gets or sets the unit type.
        /// </summary>
        [Description("Units (nominal)")]
        public string Units { get; set; }

        /// <summary>
        /// A list of all uncollected manure stores representing manure in the field and yards.
        /// </summary>
        [NonSerialized]
        public List<ManureStoreUncollected> UncollectedStores;

        /// <summary>
        /// Gets or sets the biomass decay rate each time step.
        /// </summary>
        [Description("Biomass decay rate each time step")]
        [Required, Proportion]
        public double DecayRate { get; set; }

        /// <summary>
        /// Gets or sets the moisture loss rate each time step.
        /// </summary>
        [Description("Moisture loss rate each time step")]
        [Required, Proportion]
        public double MoistureDecayRate { get; set; }

        /// <summary>
        /// Gets or sets the proportion moisture of fresh manure.
        /// </summary>
        [Description("Proportion moisture of fresh manure")]
        [Required, Proportion]
        public double ProportionMoistureFresh { get; set; }

        /// <summary>
        /// Gets or sets the maximum age manure lasts.
        /// </summary>
        [Description("Maximum age manure lasts")]
        [Units("years, months, days")]
        public AgeSpecifier MaximumAge { get; set; } = new int[] { 12, 0 };

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            UncollectedStores = [];
            Initialise();
        }

        /// <summary>An event handler responding to <c>Completed</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The e.</param>
        [EventSubscribe("Completed")]
        private void OnSimulationCompleted(object sender, EventArgs e)
        {
            UncollectedStores?.Clear();
            UncollectedStores = null;
        }

        /// <summary>
        /// Provides add uncollected manure to stores.
        /// </summary>
        /// <param name="storeName">Name of store to add manure to.</param>
        /// <param name="amount">Amount (dry weight) of manure to add.</param>
        public void AddUncollectedManure(string storeName, double amount)
        {
            ManureStoreUncollected store = UncollectedStores.Where(a => a.Name.Equals(storeName, StringComparison.CurrentCultureIgnoreCase)).FirstOrDefault();
            if (store == null)
            {
                store = new ManureStoreUncollected() { Name = storeName };
                UncollectedStores.Add(store);
            }
            ManurePool pool = store.Pools.Where(a => a.Age == 0).FirstOrDefault();
            if (pool == null)
            {
                pool = new ManurePool() { Age = 0, ProportionMoisture = ProportionMoistureFresh };
                store.Pools.Add(pool);
            }
            pool.Amount += amount;
        }

        /// <summary>An event handler responding to <c>CLEMAgeResources</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMAgeResources")]
        private void OnCLEMAgeResources(object sender, EventArgs e)
        {
            // decay Amount and Moisture of pools and age by 1 month
            foreach (ManureStoreUncollected store in UncollectedStores)
            {
                foreach (ManurePool pool in store.Pools)
                {
                    pool.Age += events.Interval;
                    pool.Amount *= DecayRate;
                    pool.ProportionMoisture *= MoistureDecayRate;
                    pool.ProportionMoisture = Math.Max(pool.ProportionMoisture, 0.05);
                }
                store.Pools.RemoveAll(a => a.Age > MaximumAge.InDays);
            }
        }

        /// <summary>
        /// Collects manure from uncollected manure stores with manure collected from freshest to oldest.
        /// </summary>
        /// <param name="storeName">Name of store to add manure to.</param>
        /// <param name="resourceLimiter">Reduction due to limited resources.</param>
        /// <param name="activity">Name of activity performing collection.</param>
        public void Collect(string storeName, double resourceLimiter, CLEMModel activity)
        {
            ManureStoreUncollected store = UncollectedStores.Where(a => a.Name.Equals(storeName, StringComparison.CurrentCultureIgnoreCase)).FirstOrDefault();
            if (store != null)
            {
                double limiter = Math.Max(Math.Min(resourceLimiter, 1.0), 0);
                double amountPossible = store.Pools.Sum(a => a.Amount) * limiter;
                double amountMoved = 0;

                while (store.Pools.Count > 0 && amountMoved < amountPossible)
                {
                    // take needed
                    double take = Math.Min(amountPossible - amountMoved, store.Pools[0].Amount);
                    amountMoved += take;
                    store.Pools[0].Amount -= take;
                    // if 0 delete
                    store.Pools.RemoveAll(a => a.Amount == 0);
                }
                this.AddToResource(amountMoved, activity, this.NameWithParent, ((storeName == "") ? "General" : storeName));
            }
        }

        /// <summary>
        /// Gets the current amount of this resource.
        /// </summary>
        public new double AmountTotal { get { return AmountRounded; } }

        /// <summary>Gets or sets the <c>AmountRounded</c> operation.</summary>
        private double AmountRounded { get { return roundedAmount; } set { roundedAmount = Math.Round(value, 9); } }
        
        /// <summary>The rounded amount value.</summary>
        private double roundedAmount;

        /// <summary>
        /// Provides initialise resource type.
        /// </summary>
        public void Initialise()
        {
            this.AmountRounded = 0;
        }

        #region transactions

        /// <summary>
        /// Adds manure to the store.
        /// </summary>
        /// <param name="resourceAmount">Object to add. This object can be double or contain additional information (e.g. Nitrogen) of food being added.</param>
        /// <param name="activity">Name of activity adding resource.</param>
        /// <param name="relatesToResource">Name of another resource that this transaction relates to.</param>
        /// <param name="category">The transaction category to use.</param>
        public new void AddToResource(object resourceAmount, CLEMModel activity, string relatesToResource, string category)
        {
            if (resourceAmount.GetType().ToString() != "System.Double")
                throw new Exception(String.Format("ResourceAmount object of type {0} is not supported Add method in {1}", resourceAmount.GetType().ToString(), this.Name));

            double amountAdded = (double)resourceAmount;
            if (amountAdded > 0)
            {
                AmountRounded += amountAdded;

                ReportTransaction(TransactionType.Gain, amountAdded, activity, relatesToResource, category, this);
            }
        }

        /// <summary>
        /// Provides set the amount in an account.
        /// </summary>
        /// <param name="newAmount">The newAmount.</param>
        public new void Set(double newAmount)
        {
            AmountRounded = newAmount;
        }

        #endregion
    }

    /// <summary>
    /// Represents individual store of uncollected manure.
    /// </summary>
    public class ManureStoreUncollected
    {
        /// <summary>
        /// Gets or sets the name of store (eg yards, paddock name etc).
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Pools of manure in this store.
        /// </summary>
        public List<ManurePool> Pools = [];
    }

    /// <summary>
    /// Represents individual uncollected manure pool to track age and decomposition.
    /// </summary>
    public class ManurePool
    {
        /// <summary>
        /// Gets or sets the age of pool (in timesteps).
        /// </summary>
        public int Age { get; set; }

        /// <summary>
        /// Gets or sets the amount (dry weight) in pool.
        /// </summary>
        public double Amount { get; set; }

        /// <summary>
        /// Gets or sets the proportion water in pool.
        /// </summary>
        public double ProportionMoisture { get; set; }

        /// <summary>
        /// Gets the calculated wet weight of pool.
        /// </summary>
        /// <returns>Wet weight.</returns>
        public double WetWeight
        {
            get
            {
                return Amount * (1 + ProportionMoisture);
            }
        }
    }
}




