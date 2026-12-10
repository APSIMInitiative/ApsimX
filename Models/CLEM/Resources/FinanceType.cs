using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a finance store such as a bank account.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(Finance))]
    [Description("This resource represents a finance store (e.g. general bank account)")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Finance/FinanceType.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class FinanceType : CLEMResourceTypeBase, IResourceWithTransactionType, IResourceType
    {
        /// <inheritdoc/>
        [Description("Units")]
        public string Units { get { return (Parent as Finance).CurrencyName; } }

        /// <summary>
        /// Gets or sets the opening balance.
        /// </summary>
        [Description("Opening balance")]
        [Required]
        [Core.Display(Format = "N2")]
        public double OpeningBalance { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether enforce withdrawal limit.
        /// </summary>
        [Description("Enforce withdrawal limit (false, no limit to spending)")]
        [Required]
        public bool EnforceWithdrawalLimit { get; set; }

        /// <summary>
        /// Gets or sets the amount this account can be withdrawn to (-ve).
        /// </summary>
        [Description("Withdrawal limit (<0 credit, 0 no credit)")]
        [Core.Display(EnabledCallback = "WithdrawalLimitEnabled")]
        [Required]
        public double WithdrawalLimit { get; set; }

        /// <summary>
        /// Gets or sets the interest rate (%) charged on negative balance.
        /// </summary>
        [Description("Interest rate charged on negative balance")]
        [Required, Percentage]
        [Units("%")]
        public double InterestRateCharged { get; set; }

        /// <summary>
        /// Gets or sets the interest rate (%) paid on positive balance.
        /// </summary>
        [Description("Interest rate paid on positive balance")]
        [Required, Percentage]
        [Units("%")]
        public double InterestRatePaid { get; set; }

        /// <summary>
        /// Gets the current funds available.
        /// </summary>
        public double FundsAvailable
        {
            get
            {
                if (!EnforceWithdrawalLimit)
                {
                    return double.PositiveInfinity;
                }
                else
                {
                    return AmountAvailable - WithdrawalLimit;
                }
            }
        }

        /// <summary>
        /// Gets the account's current balance.
        /// </summary>
        public double Balance { get { return AmountAvailable; } }

        /// <inheritdoc/>
        [Core.Display(Format = "N2")]
        public new double AmountTotal => FundsAvailable;

        /// <inheritdoc/>
        public new double? Value => null;

        /// <summary>
        /// Determines whether the withdrawal limit has been set.
        /// </summary>
        /// <returns>True if the withdrawal limit is enabled, otherwise false.</returns>
        public bool WithdrawalLimitEnabled()
        {
            return EnforceWithdrawalLimit;
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            if (OpeningBalance > 0)
            {
                AddToResource(OpeningBalance, null, null, "Opening balance");
            }
        }

        #region Transactions

        /// <inheritdoc/>
        public new void AddToResource(object resourceAmount, CLEMModel activity, string relatesToResource, string category)
        {
            double multiplier = 0;
            double amountAdded;
            switch (resourceAmount)
            {
                case ResourceRequest _:
                    amountAdded = (resourceAmount as ResourceRequest).Required;
                    multiplier = (resourceAmount as ResourceRequest).MarketTransactionMultiplier;
                    break;
                case double _:
                    amountAdded = (double)resourceAmount;
                    break;
                default:
                    throw new Exception($"ResourceAmount object of type [{resourceAmount.GetType().Name}] is not supported in [r={Name}]");
            }

            if (amountAdded > 0)
            {
                Add(amountAdded);

                ReportTransaction(TransactionType.Gain, amountAdded, activity, relatesToResource, category, this);

                // if this request aims to trade with a market see if we need to set up details for the first time
                if (multiplier > 0)
                {
                    FindEquivalentMarketStore();
                    if (EquivalentMarketStore != null)
                    {
                        (resourceAmount as ResourceRequest).Required *= (resourceAmount as ResourceRequest).MarketTransactionMultiplier;
                        (resourceAmount as ResourceRequest).MarketTransactionMultiplier = 0;
                        (resourceAmount as ResourceRequest).Category = "Farm transaction";
                        (resourceAmount as ResourceRequest).RelatesToResource = EquivalentMarketStore.NameWithParent;
                        (EquivalentMarketStore as FinanceType).RemoveFromResource(resourceAmount as ResourceRequest);
                    }
                }
            }
        }

        /// <inheritdoc/>
        protected double Remove(double amountToRemove, ResourceRequest pendingRequestActivity)
        {
            if (this.EnforceWithdrawalLimit)
            {
                amountToRemove = Math.Min(amountToRemove, FundsAvailable);
            }
            double amountRemoved = base.RemoveFromResource(amountToRemove, pendingRequestActivity);
            return amountRemoved;
        }

        /// <inheritdoc/>
        public new void Set(double newAmount)
        {
            newAmount = Math.Round(newAmount, 2, MidpointRounding.ToEven);
            base.Set(newAmount);
        }

        #endregion

    }
}

