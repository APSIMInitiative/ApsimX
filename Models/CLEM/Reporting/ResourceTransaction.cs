using Models.CLEM.Resources;
using System;

namespace Models.CLEM.Reporting
{
    /// <summary>
    /// Represents a resource transaction used for reporting.
    /// </summary>
    [Serializable]
    public class ResourceTransaction
    {
        /// <summary>
        /// Gets or sets the resource type in transaction.
        /// </summary>
        public CLEMResourceTypeBase ResourceType { get; set; }

        /// <summary>
        /// Gets or sets the sender activity.
        /// </summary>
        public CLEMModel Activity { get; set; }

        /// <summary>
        /// Gets or sets the category for data analysis and summary.
        /// </summary>
        public string Category { get; set; }

        /// <summary>
        /// Gets or sets the resource this transaction relates to for data analysis and summary.
        /// </summary>
        public string RelatesToResource { get; set; }

        /// <summary>
        /// Gets the amount added.
        /// </summary>
        public double Gain
        {
            get
            {
                return (TransactionType == TransactionType.Gain) ? Amount : 0;
            }
        }

        /// <summary>
        /// Gets the amount removed.
        /// </summary>
        public double Loss
        {
            get
            {
                return (TransactionType == TransactionType.Loss) ? Amount * -1 : 0;
            }
        }

        /// <summary>
        /// Gets or sets a value specifying the transaction type.
        /// </summary>
        public TransactionType TransactionType { get; set; }

        /// <summary>
        /// Gets or sets the the amount of the transaction.
        /// </summary>
        public double Amount { get; set; }

        /// <summary>
        /// Provides the specified substring of the category based on "." delimited levels.
        /// </summary>
        /// <param name="level">The index of the level to return.</param>
        /// <returns>Category by level string.</returns>
        public string CategoryByLevel(int level)
        {
            if (level == 0)
            {
                return Category;
            }
            else
            {
                string[] parts = Category.Split('.');
                if (parts.Length >= level)
                {
                    if (parts[level - 1].Contains("@RelatesTo"))
                        return parts[level - 1].Replace("@RelatesTo", RelatesToResource);
                    return parts[level - 1];
                }
                return "";
            }
        }

        /// <summary>
        /// Allows inclusion of -ve in losses.
        /// </summary>
        /// <param name="lossesAsNegative">A value indicating whether to convert losses to negative.</param>
        /// <returns>The modified amount.</returns>
        public double AmountModifiedForLoss(bool lossesAsNegative)
        {
            double amount = Amount;
            if (lossesAsNegative && TransactionType == TransactionType.Loss)
            {
                amount *= -1;
            }
            return amount;
        }

        /// <summary>
        /// Gets or sets the object to store specific extra information such as cohort details.
        /// </summary>
        public object ExtraInformation { get; set; }

        /// <summary>
        /// Converts transaction to another value using ResourceType supplied converter.
        /// </summary>
        /// <param name="converterName">Name of converter to use.</param>
        /// <param name="transactionType">A value indicating whether it is a Gain or Loss to convert.</param>
        /// <param name="reportLossesAsNegative">A value indicating whether to report losses as negative values.</param>
        /// <returns>Value to report.</returns>
        public object ConvertTo(string converterName, string transactionType, bool reportLossesAsNegative)
        {
            if (ResourceType != null)
            {
                double amount = 0;
                switch (transactionType.ToLower())
                {
                    case "gain":
                        amount = this.Gain;
                        break;
                    case "loss":
                        amount = this.Loss;
                        if (!reportLossesAsNegative)
                        {
                            amount *= -1;
                        }
                        break;
                    default:

                        break;
                }
                return (ResourceType as CLEMResourceTypeBase).ConvertTo(converterName, amount);
            }
            return null;
        }

        /// <summary>
        /// Converts transaction to another value using ResourceType supplied converter and the transaction type.
        /// </summary>
        /// <param name="converterName">Name of converter to use.</param>
        /// <param name="reportLossesAsNegative">A value indicating whether to report losses as negative.</param>
        /// <returns>Value to report.</returns>
        public object ConvertTo(string converterName, bool reportLossesAsNegative)
        {
            if (ResourceType != null)
            {
                double amount = Amount * ((reportLossesAsNegative && TransactionType == TransactionType.Loss) ? 1 : -1);
                return (ResourceType as CLEMResourceTypeBase).ConvertTo(converterName, amount);
            }
            return null;
        }
    }

    /// <summary>
    /// Represents transaction details supplied in transaction events.
    /// </summary>
    [Serializable]
    public class TransactionEventArgs : EventArgs
    {
        /// <summary>
        /// Gets or sets the transaction details.
        /// </summary>
        public ResourceTransaction Transaction { get; set; }
    }
}
