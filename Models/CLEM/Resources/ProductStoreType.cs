using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.ComponentModel.DataAnnotations;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a product type.
    /// </summary>
    /// <remarks>
    /// These are used to store and provide products on the farm that do not belong an other resource types (e.g
    /// wool, cotton, timber, etc.).
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ProductStore))]
    [Description("This resource represents a product store (e.g. cotton)")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Products/ProductStoreType.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class ProductStoreType : CLEMResourceTypeBase, IResourceType, IResourceWithTransactionType
    {
        /// <summary>
        /// Gets or sets the unit type.
        /// </summary>
        [Description("Units (nominal)")]
        public string Units { get; set; }

        /// <summary>
        /// Gets or sets the starting amount.
        /// </summary>
        [Description("Starting amount")]
        [Required]
        public double StartingAmount { get; set; }

        /// <summary>
        /// Gets the current amount of this resource.
        /// </summary>
        public double Amount { get { return AmountRounded; } }

        /// <summary>
        /// Gets or sets the rounded amount.
        /// </summary>
        double AmountRounded { get { return roundedAmount; } set { roundedAmount = Math.Round(value, 9); } }

        /// <summary>The rounded amount value.</summary>
        [NonSerialized]
        private double roundedAmount;

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            this.AmountRounded = 0;
            if (StartingAmount > 0)
                AddToResource(StartingAmount, null, null, "Starting value");
        }

        #region transactions

        /// <inheritdoc/>
        public new void AddToResource(object resourceAmount, CLEMModel activity, string relatesToResource, string category)
        {
            var amountAdded = resourceAmount switch
            {
                FoodResourcePacket _ => (resourceAmount as FoodResourcePacket).Amount,
                double _ => (double)resourceAmount,
                _ => throw new Exception($"ResourceAmount object of type [{resourceAmount.GetType().Name}] is not supported in [r={Name}]"),
            };
            if (amountAdded > 0)
            {
                AmountRounded += amountAdded;

                ReportTransaction(TransactionType.Gain, amountAdded, activity, relatesToResource, category, this);
            }
        }

        /// <inheritdoc/>
        public new void RemoveFromResource(ResourceRequest request)
        {
            if (request.Required == 0)
                return;

            // if this request aims to trade with a market see if we need to set up details for the first time
            if (request.MarketTransactionMultiplier > 0)
                FindEquivalentMarketStore();

            // avoid taking too much
            double amountRemoved = request.Required;
            amountRemoved = Math.Min(this.Amount, amountRemoved);
            this.AmountRounded -= amountRemoved;

            // send to market if needed
            if (request.MarketTransactionMultiplier > 0 && EquivalentMarketStore != null)
                (EquivalentMarketStore as ProductStoreType).AddToResource(amountRemoved * request.MarketTransactionMultiplier, request.ActivityModel, this.NameWithParent, "Farm sales");

            request.Provided = amountRemoved;
            if (amountRemoved > 0)
            {
                ReportTransaction(TransactionType.Loss, amountRemoved, request.ActivityModel, request.RelatesToResource, request.Category, this);
            }
        }

        /// <inheritdoc />
        public new void Set(double newAmount)
        {
            AmountRounded = newAmount;
        }

        #endregion
    }
}


